using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

internal enum SaveState
{
    Saved,
    Saving,
    /// <summary>A slot is empty. The server keeps the last complete loadout.</summary>
    Incomplete,
    Failed,
}

/// <summary>
/// The loadout being edited, without any Godot types. Every change that leaves the loadout complete is saved
/// at once. An incomplete loadout is never sent.
/// </summary>
internal sealed class LoadoutEditor(ILoadoutClient client, IEconomyClient economy)
{
    public const int SlotCount = 4;

    private readonly PawnTypeId?[] _slots = new PawnTypeId?[SlotCount];
    private HashSet<PawnTypeId> _ownedPawns = [];
    private HashSet<CommanderId> _ownedCommanders = [];
    private ShopResponse? _shop;
    private PlayerLoadout? _saved;
    private bool _refreshing;
    private bool _saving;
    /// <summary>Grows with every purchase, so that an answer asked for before it is not used after it.</summary>
    private int _purchases;

    /// <summary>Raised after every change of the state below.</summary>
    public event Action? Changed;

    public IReadOnlyList<PawnDefinition> Pawns { get; private set; } = [];
    public IReadOnlyList<CommanderDefinition> Commanders { get; private set; } = [];
    public IReadOnlyList<PawnSetDefinition> Sets { get; private set; } = [];
    public IReadOnlyList<PawnTypeId?> Slots => _slots;
    public CommanderId? Commander { get; private set; }

    public bool IsLoaded { get; private set; }
    public Error? LoadError { get; private set; }
    public Error? SaveError { get; private set; }

    public int MissingPawns => _slots.Count(slot => slot is null);
    public bool IsComplete => MissingPawns == 0 && Commander is not null;

    public SaveState SaveState =>
        !IsComplete ? SaveState.Incomplete
        : _saving ? SaveState.Saving
        : SaveError is not null ? SaveState.Failed
        : SaveState.Saved;

    public bool Owns(PawnTypeId pawn) => _ownedPawns.Contains(pawn);
    public bool Owns(CommanderId commander) => _ownedCommanders.Contains(commander);

    /// <summary>Slot that holds the pawn, or -1.</summary>
    public int SlotOf(PawnTypeId pawn) => Array.IndexOf(_slots, pawn);

    public PawnDefinition? Pawn(PawnTypeId? id) => Pawns.FirstOrDefault(pawn => pawn.Id == id);

    /// <param name="set">In the order of the set. <c>null</c> means all pawns, also those without a set.</param>
    public IEnumerable<PawnDefinition> PawnsWith(Func<AbilityDefinition, bool> matches, PawnSetDefinition? set = null) =>
        (set is null ? Pawns : set.Pawns.Select(id => Pawn(id)).OfType<PawnDefinition>()).Where(pawn => matches(pawn.Ability));

    /// <summary>A purchase is on its way to the server.</summary>
    public bool IsBuying { get; private set; }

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
                Fill(catalog.Value, collection.Value, loadout.Value.Loadout);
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
        BuyAsync(PriceOf(pawn), currency, amount => economy.BuyPawnAsync(pawn, currency, amount, cancellationToken), () => _ownedPawns.Add(pawn), cancellationToken);

    /// <inheritdoc cref="BuyAsync(PawnTypeId, Currency, CancellationToken)"/>
    public Task<Error?> BuyAsync(CommanderId commander, Currency currency, CancellationToken cancellationToken = default) =>
        BuyAsync(PriceOf(commander), currency, amount => economy.BuyCommanderAsync(commander, currency, amount, cancellationToken), () => _ownedCommanders.Add(commander), cancellationToken);

    private async Task<Error?> BuyAsync(
        Price? price, Currency currency, Func<int, Task<Result<ShopResponse>>> request, Action addToCollection, CancellationToken cancellationToken)
    {
        if (IsBuying || price is null) return null;
        IsBuying = true;
        _purchases++;
        Changed?.Invoke();
        Result<ShopResponse> result;
        try
        {
            result = await request(currency == Currency.Crowns ? price.Crowns : price.Runes);
        }
        catch (Exception exception)
        {
            result = Result<ShopResponse>.Fail(ErrorCode.Unknown, exception.Message);
        }

        if (result.IsSuccess)
        {
            addToCollection();
            _shop = result.Value;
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
        var empty = Array.IndexOf(_slots, null);
        return empty >= 0 && SlotOf(pawn) < 0 && Place(pawn, empty);
    }

    /// <summary>Puts the pawn into the slot. A pawn that is already in another slot trades places, so there are no duplicates.</summary>
    public bool Place(PawnTypeId pawn, int slot)
    {
        if (!Owns(pawn) || Pawn(pawn) is null) return false;
        var previous = SlotOf(pawn);
        if (previous >= 0) _slots[previous] = _slots[slot];
        _slots[slot] = pawn;
        OnEdited();
        return true;
    }

    public void Remove(PawnTypeId pawn)
    {
        var slot = SlotOf(pawn);
        if (slot < 0) return;
        _slots[slot] = null;
        OnEdited();
    }

    public bool Choose(CommanderId commander)
    {
        if (!Owns(commander) || Commanders.All(c => c.Id != commander)) return false;
        Commander = commander;
        OnEdited();
        return true;
    }

    public void RetrySave() => OnEdited();

    private void Fill(CatalogResponse catalog, CollectionResponse collection, PlayerLoadout loadout)
    {
        Pawns = catalog.Pawns;
        Commanders = catalog.Commanders;
        Sets = catalog.Sets;
        Fill(collection);

        // Whatever this client cannot show or the player does not own leaves an empty slot to fill.
        var usable = loadout.Pawns.Distinct().Where(id => Owns(id) && Pawn(id) is not null).Take(SlotCount).ToList();
        for (var slot = 0; slot < SlotCount; slot++) _slots[slot] = slot < usable.Count ? usable[slot] : null;
        Commander = Owns(loadout.Commander) && Commanders.Any(c => c.Id == loadout.Commander) ? loadout.Commander : null;

        _saved = loadout;
        IsLoaded = true;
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

    /// <summary>One request at a time. Changes made during a request are sent after it, only the newest one.</summary>
    private async Task SaveAsync()
    {
        _saving = true;
        while (Snapshot() is { } loadout && !Same(loadout, _saved))
        {
            var error = await SendAsync(loadout);
            if (error is null)
            {
                _saved = loadout;
            }
            else if (Snapshot() is not { } newest || Same(newest, loadout))
            {
                SaveError = error;
                break;
            }
        }
        _saving = false;
        Changed?.Invoke();
    }

    private async Task<Error?> SendAsync(PlayerLoadout loadout)
    {
        try
        {
            return (await client.SaveLoadoutAsync(loadout)).Error;
        }
        catch (Exception exception)
        {
            return new Error(ErrorCode.Unknown, exception.Message);
        }
    }

    private PlayerLoadout? Snapshot() =>
        IsComplete ? new PlayerLoadout([.. _slots.Select(slot => slot!.Value)], Commander!.Value) : null;

    private static bool Same(PlayerLoadout a, PlayerLoadout? b) =>
        b is not null && a.Commander == b.Commander && a.Pawns.SequenceEqual(b.Pawns);
}
