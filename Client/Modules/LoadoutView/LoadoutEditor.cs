using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

internal enum SaveState
{
    Saved,
    Saving,
    /// <summary>A pawn or the commander is missing, so the player cannot start a match.</summary>
    Incomplete,
    Failed,
}

/// <summary>
/// The loadouts of the player, one of them being edited, without any Godot types. Every change is saved at once. The open loadout plays in
/// the next match, and an incomplete one blocks its start.
/// </summary>
internal sealed class LoadoutEditor(ILoadoutClient client, IEconomyClient economy)
{
    public const int SlotCount = PlayerLoadout.PawnCount;

    /// <summary>One loadout of the player, as it is on the screen.</summary>
    private sealed class Draft
    {
        public readonly PawnTypeId?[] Slots = new PawnTypeId?[SlotCount];
        public CommanderId? Commander;
        /// <summary>What the server has.</summary>
        public PlayerLoadout? Saved;

        /// <summary>The server does not keep the places of the gaps.</summary>
        public PlayerLoadout Loadout => new([.. Slots.OfType<PawnTypeId>()], Commander);
    }

    private Draft[] _drafts = [new()];
    /// <summary>Number of the active loadout on the server.</summary>
    private int _savedNumber = 1;
    private HashSet<PawnTypeId> _ownedPawns = [];
    private HashSet<CommanderId> _ownedCommanders = [];
    private ShopResponse? _shop;
    private bool _refreshing;
    private bool _saving;
    /// <summary>Grows with every purchase, so that an answer asked for before it is not used after it.</summary>
    private int _purchases;

    /// <summary>Raised after every change of the state below.</summary>
    public event Action? Changed;

    /// <summary>Raised when the server has saved the open loadout.</summary>
    public event Action<PlayerLoadout>? Saved;

    public IReadOnlyList<PawnDefinition> Pawns { get; private set; } = [];
    public IReadOnlyList<CommanderDefinition> Commanders { get; private set; } = [];
    public IReadOnlyList<PawnSetDefinition> Sets { get; private set; } = [];
    public IReadOnlyList<PawnTypeId?> Slots => Current.Slots;
    public CommanderId? Commander => Current.Commander;

    /// <summary>How many loadouts there are. A server from before they were added keeps one.</summary>
    public int Count => _drafts.Length;
    /// <summary>Number of the open loadout, from 1.</summary>
    public int Number { get; private set; } = 1;
    private Draft Current => _drafts[Number - 1];

    public bool IsLoaded { get; private set; }
    public Error? LoadError { get; private set; }
    public Error? SaveError { get; private set; }

    public int MissingPawns => Current.Slots.Count(slot => slot is null);
    public bool IsComplete => MissingPawns == 0 && Commander is not null;

    public SaveState SaveState =>
        SaveError is not null ? SaveState.Failed
        : !IsComplete ? SaveState.Incomplete
        : _saving ? SaveState.Saving
        : SaveState.Saved;

    public bool Owns(PawnTypeId pawn) => _ownedPawns.Contains(pawn);
    public bool Owns(CommanderId commander) => _ownedCommanders.Contains(commander);

    /// <summary>Slot that holds the pawn, or -1.</summary>
    public int SlotOf(PawnTypeId pawn) => Array.IndexOf(Current.Slots, pawn);

    public PawnDefinition? Pawn(PawnTypeId? id) => Pawns.FirstOrDefault(pawn => pawn.Id == id);

    /// <summary>The pawns of the open loadout come first, in the order of their slots.</summary>
    /// <param name="set">In the order of the set. <c>null</c> means all pawns, also those without a set.</param>
    public IEnumerable<PawnDefinition> PawnsWith(Func<AbilityDefinition, bool> matches, PawnSetDefinition? set = null) =>
        (set is null ? Pawns : set.Pawns.Select(id => Pawn(id)).OfType<PawnDefinition>())
            .Where(pawn => matches(pawn.Ability))
            .OrderBy(pawn => SlotOf(pawn.Id) is >= 0 and var slot ? slot : SlotCount);

    /// <summary>A purchase is on its way to the server.</summary>
    public bool IsBuying { get; private set; }

    /// <summary>Runes for a set that the last purchase completed, otherwise 0.</summary>
    public int CompletedSetRunes { get; private set; }

    /// <summary>What the player can spend. <c>null</c> until the shop answers.</summary>
    public Wallet? Wallet => _shop?.Wallet;

    /// <summary>Price of a pawn that is for sale now. <c>null</c> for an owned one, and when the shop did not answer.</summary>
    public Price? PriceOf(PawnTypeId pawn) => Owns(pawn) ? null : _shop?.Pawns.FirstOrDefault(offer => offer.Pawn == pawn)?.Price;

    /// <summary>As for a pawn.</summary>
    public Price? PriceOf(CommanderId commander) =>
        Owns(commander) ? null : _shop?.Commanders.FirstOrDefault(offer => offer.Commander == commander)?.Price;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadError = null;
        Changed?.Invoke();
        try
        {
            var catalogTask = client.GetCatalogAsync(cancellationToken);
            var collectionTask = client.GetCollectionAsync(cancellationToken);
            var loadoutTask = client.GetLoadoutAsync(cancellationToken);
            await Task.WhenAll(catalogTask, collectionTask, loadoutTask);
            var (catalog, collection, loadout) = (await catalogTask, await collectionTask, await loadoutTask);

            if (catalog.IsSuccess && collection.IsSuccess && loadout.IsSuccess)
                Fill(catalog.Value, collection.Value, loadout.Value);
            else
                LoadError = catalog.Error ?? collection.Error ?? loadout.Error;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            LoadError = new Error(ErrorCode.Unknown, exception.Message);
        }
        Changed?.Invoke();
        await RefreshAsync(cancellationToken);
    }

    /// <summary>
    /// Looks up what was bought since the last time and what the missing pawns cost. Does nothing when nothing is missing.
    /// The screen works without the answer, so a failure is not reported.
    /// </summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!IsLoaded || _refreshing || IsBuying || (Pawns.All(pawn => Owns(pawn.Id)) && Commanders.All(commander => Owns(commander.Id)))) return;
        await ReadAsync(cancellationToken);
    }

    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        _refreshing = true;
        var purchases = _purchases;
        try
        {
            var collectionTask = client.GetCollectionAsync(cancellationToken);
            var shopTask = economy.GetShopAsync(cancellationToken);
            await Task.WhenAll(collectionTask, shopTask);
            if (purchases != _purchases) return;
            if ((await collectionTask).Value is { } collection) Fill(collection);
            if ((await shopTask).Value is { } shop) _shop = shop;
        }
        catch (Exception)
        {
            // Without a price the pawn is only darkened.
            return;
        }
        finally
        {
            _refreshing = false;
        }
        Changed?.Invoke();
    }

    /// <summary>Buys a pawn at the price from <see cref="PriceOf(PawnTypeId)"/>. The server decides whether it succeeds.</summary>
    /// <returns><c>null</c> on success, and when there was nothing to buy.</returns>
    public Task<Error?> BuyAsync(PawnTypeId pawn, Currency currency, CancellationToken cancellationToken = default) =>
        BuyAsync(PriceOf(pawn), currency, amount => economy.BuyPawnAsync(pawn, currency, amount, cancellationToken), () => _ownedPawns.Add(pawn), cancellationToken, pawn);

    /// <inheritdoc cref="BuyAsync(PawnTypeId, Currency, CancellationToken)"/>
    public Task<Error?> BuyAsync(CommanderId commander, Currency currency, CancellationToken cancellationToken = default) =>
        BuyAsync(PriceOf(commander), currency, amount => economy.BuyCommanderAsync(commander, currency, amount, cancellationToken), () => _ownedCommanders.Add(commander), cancellationToken);

    private async Task<Error?> BuyAsync(
        Price? price, Currency currency, Func<int, Task<Result<ShopResponse>>> request, Action addToCollection, CancellationToken cancellationToken, PawnTypeId? pawn = null)
    {
        if (IsBuying || price is null) return null;
        IsBuying = true;
        _purchases++;
        CompletedSetRunes = 0;
        var amount = currency == Currency.Crowns ? price.Crowns : price.Runes;
        var runesLeft = (Wallet?.Runes ?? 0) - (currency == Currency.Runes ? amount : 0);
        Changed?.Invoke();
        Result<ShopResponse> result;
        try
        {
            result = await request(amount);
        }
        catch (Exception exception)
        {
            result = Result<ShopResponse>.Fail(ErrorCode.Unknown, exception.Message);
        }

        if (result.IsSuccess)
        {
            addToCollection();
            _shop = result.Value;
            // The server pays for a full set together with its last pawn.
            if (Sets.FirstOrDefault(set => pawn is { } id && set.Pawns.Contains(id)) is { } set && set.Pawns.Count(Owns) == PawnSetDefinition.Size)
                CompletedSetRunes = Math.Max(0, result.Value.Wallet.Runes - runesLeft);
        }
        // The prices are out of date, or it is not known whether the request arrived.
        else await ReadAsync(cancellationToken);
        IsBuying = false;
        Changed?.Invoke();
        return result.Error;
    }

    /// <summary>Puts the pawn into the first empty slot. Returns <c>false</c> when there is none.</summary>
    public bool Add(PawnTypeId pawn)
    {
        var empty = Array.IndexOf(Current.Slots, null);
        return empty >= 0 && SlotOf(pawn) < 0 && Place(pawn, empty);
    }

    /// <summary>Puts the pawn into the slot. A pawn that is already in another slot trades places, so there are no duplicates.</summary>
    public bool Place(PawnTypeId pawn, int slot)
    {
        if (!Owns(pawn) || Pawn(pawn) is null) return false;
        var previous = SlotOf(pawn);
        if (previous >= 0) Current.Slots[previous] = Current.Slots[slot];
        Current.Slots[slot] = pawn;
        OnEdited();
        return true;
    }

    public void Remove(PawnTypeId pawn)
    {
        var slot = SlotOf(pawn);
        if (slot < 0) return;
        Current.Slots[slot] = null;
        OnEdited();
    }

    public bool Choose(CommanderId commander)
    {
        if (!Owns(commander) || Commanders.All(c => c.Id != commander)) return false;
        Current.Commander = commander;
        OnEdited();
        return true;
    }

    public void RemoveCommander()
    {
        if (Commander is null) return;
        Current.Commander = null;
        OnEdited();
    }

    /// <summary>Opens another loadout, which then plays in the next match.</summary>
    public void Open(int number)
    {
        if (number == Number || number < 1 || number > Count) return;
        Number = number;
        OnEdited();
    }

    public void RetrySave() => OnEdited();

    private void Fill(CatalogResponse catalog, CollectionResponse collection, LoadoutResponse loadouts)
    {
        Pawns = catalog.Pawns;
        Commanders = catalog.Commanders;
        Sets = catalog.Sets;
        Fill(collection);

        _drafts = [.. (loadouts.All ?? [loadouts.Loadout]).Select(DraftOf)];
        Number = _savedNumber = loadouts.Number;
        IsLoaded = true;
    }

    /// <summary>Whatever this client cannot show or the player does not own leaves an empty slot to fill.</summary>
    private Draft DraftOf(PlayerLoadout loadout)
    {
        var draft = new Draft();
        var usable = loadout.Pawns.Distinct().Where(id => Owns(id) && Pawn(id) is not null).Take(SlotCount).ToList();
        for (var slot = 0; slot < usable.Count; slot++) draft.Slots[slot] = usable[slot];
        if (loadout.Commander is { } commander && Owns(commander) && Commanders.Any(c => c.Id == commander)) draft.Commander = commander;
        // What was left out is not a change of the player, so it is not saved until they edit this loadout.
        draft.Saved = draft.Loadout;
        return draft;
    }

    private void Fill(CollectionResponse collection)
    {
        _ownedPawns = [.. collection.Pawns];
        _ownedCommanders = [.. collection.Commanders];
    }

    private void OnEdited()
    {
        SaveError = null;
        if (!_saving) _ = SaveAsync();
        Changed?.Invoke();
    }

    /// <summary>One request at a time. Changes made during a request are sent after it, only the newest state of each loadout.</summary>
    private async Task SaveAsync()
    {
        _saving = true;
        while (NextToSave() is { } next)
        {
            var error = await SendAsync(next.Number, next.Loadout);
            if (error is null)
            {
                _drafts[next.Number - 1].Saved = next.Loadout;
                _savedNumber = next.Number;
                if (next.Number == Number) Saved?.Invoke(next.Loadout);
            }
            else if (NextToSave() is not { } newest || newest.Number == next.Number && Same(newest.Loadout, next.Loadout))
            {
                SaveError = error;
                break;
            }
        }
        _saving = false;
        Changed?.Invoke();
    }

    /// <summary>The open loadout goes last, because the server plays the one it got last.</summary>
    private (int Number, PlayerLoadout Loadout)? NextToSave()
    {
        foreach (var number in Enumerable.Range(1, Count).OrderBy(number => number == Number))
            if (!Same(_drafts[number - 1].Loadout, _drafts[number - 1].Saved) || number == Number && number != _savedNumber)
                return (number, _drafts[number - 1].Loadout);
        return null;
    }

    private async Task<Error?> SendAsync(int number, PlayerLoadout loadout)
    {
        try
        {
            return (await client.SaveLoadoutAsync(loadout, number)).Error;
        }
        catch (Exception exception)
        {
            return new Error(ErrorCode.Unknown, exception.Message);
        }
    }

    private static bool Same(PlayerLoadout a, PlayerLoadout? b) =>
        b is not null && a.Commander == b.Commander && a.Pawns.SequenceEqual(b.Pawns);
}
