using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.ShopView;

/// <summary>One of the four places of a set.</summary>
/// <param name="Pawn"><c>null</c> for a pawn that will join later.</param>
/// <param name="NameKey"><c>null</c> when it has no name yet.</param>
/// <param name="Offer"><c>null</c> for an owned pawn, and for one that is not for sale.</param>
internal sealed record PawnPlace(PawnDefinition? Pawn, string? NameKey, bool IsOwned, PawnOffer? Offer);

/// <param name="Offer">The missing pawns together, or <c>null</c>.</param>
internal sealed record SetShelf(PawnSetDefinition Set, IReadOnlyList<PawnPlace> Places, SetOffer? Offer)
{
    public int Owned => Places.Count(place => place.IsOwned);
}

internal sealed record CommanderPlace(CommanderDefinition Commander, bool IsOwned, CommanderOffer? Offer);

/// <summary>What a purchase gave.</summary>
/// <param name="CompletedSetRunes">Runes for a set that this purchase completed, otherwise 0.</param>
internal sealed record Bought(IReadOnlyList<PawnDefinition> Pawns, CommanderDefinition? Commander, int CompletedSetRunes);

/// <summary>What the shop has for this player, without any Godot types. The server decides about every price and purchase.</summary>
internal sealed class ShopState(ILoadoutClient loadout, IEconomyClient economy, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private HashSet<PawnTypeId> _ownedPawns = [];
    private HashSet<CommanderId> _ownedCommanders = [];
    private CatalogResponse? _catalog;
    private ShopResponse? _shop;
    private long _received;
    private bool _refreshing;

    /// <summary>Raised after every change of the state below.</summary>
    public event Action? Changed;

    public bool IsLoaded => _shop is not null;
    public Error? LoadError { get; private set; }
    /// <summary>A purchase or the gift is on its way to the server.</summary>
    public bool IsBusy { get; private set; }

    public Wallet Wallet => _shop?.Wallet ?? new Wallet(0, 0);
    public int? GiftCrowns => _shop?.GiftCrowns;
    public IReadOnlyList<PawnPlace> Today => _shop is null ? [] : [.. _shop.Today.Select(id => Place(id)).Where(place => place.Offer is not null)];
    public IReadOnlyList<SetShelf> Sets { get; private set; } = [];
    public IReadOnlyList<CommanderPlace> Commanders { get; private set; } = [];

    /// <summary>Until new offers and a new gift.</summary>
    public TimeSpan TimeLeft
    {
        get
        {
            var left = TimeSpan.FromMilliseconds(_shop?.DayEndsInMs ?? 0) - _time.GetElapsedTime(_received);
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public SetShelf? ShelfOf(PawnTypeId pawn) => Sets.FirstOrDefault(shelf => shelf.Set.Pawns.Contains(pawn));

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadError = null;
        Changed?.Invoke();
        var error = await ReadAsync(cancellationToken);
        if (cancellationToken.IsCancellationRequested) return;
        if (!IsLoaded) LoadError = error;
        Changed?.Invoke();
    }

    /// <summary>Reads everything again, e.g. after a match or when a new day has started. After a failure the old state stays.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!IsLoaded || IsBusy || _refreshing) return;
        if (await ReadAsync(cancellationToken) is null && !cancellationToken.IsCancellationRequested) Changed?.Invoke();
    }

    public Task<(Bought? Bought, Error? Error)> BuyAsync(PawnOffer offer, Currency currency, CancellationToken cancellationToken = default) =>
        BuyAsync([offer.Pawn], null, currency == Currency.Runes ? offer.Price.Runes : 0,
            () => economy.BuyPawnAsync(offer.Pawn, currency, Amount(offer.Price, currency), cancellationToken), cancellationToken);

    public Task<(Bought? Bought, Error? Error)> BuyAsync(CommanderOffer offer, Currency currency, CancellationToken cancellationToken = default) =>
        BuyAsync([], offer.Commander, 0,
            () => economy.BuyCommanderAsync(offer.Commander, currency, Amount(offer.Price, currency), cancellationToken), cancellationToken);

    public Task<(Bought? Bought, Error? Error)> BuyAsync(SetOffer offer, CancellationToken cancellationToken = default) =>
        BuyAsync(offer.Pawns, null, offer.Runes, () => economy.BuySetAsync(offer.Set, offer.Runes, cancellationToken), cancellationToken);

    public async Task<Error?> TakeGiftAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy || GiftCrowns is null) return null;
        return (await SendAsync(() => economy.TakeGiftAsync(cancellationToken), cancellationToken)).Error;
    }

    public static int Amount(Price price, Currency currency) => currency == Currency.Crowns ? price.Crowns : price.Runes;

    /// <summary>How much more the player needs, 0 when they can pay.</summary>
    public int Missing(Currency currency, int amount) => Math.Max(0, amount - (currency == Currency.Crowns ? Wallet.Crowns : Wallet.Runes));

    private async Task<(Bought?, Error?)> BuyAsync(
        IReadOnlyList<PawnTypeId> pawns, CommanderId? commander, int runesPaid, Func<Task<Result<ShopResponse>>> request, CancellationToken cancellationToken)
    {
        if (IsBusy) return (null, null);
        var runesBefore = Wallet.Runes;
        var (shop, error) = await SendAsync(request, cancellationToken, () =>
        {
            _ownedPawns.UnionWith(pawns);
            if (commander is { } id) _ownedCommanders.Add(id);
        });
        if (shop is null) return (null, error);

        var isComplete = pawns.Count > 0 && ShelfOf(pawns[0]) is { Owned: PawnSetDefinition.Size };
        return (new Bought(
            [.. _catalog!.Pawns.Where(pawn => pawns.Contains(pawn.Id))],
            _catalog.Commanders.FirstOrDefault(c => c.Id == commander),
            isComplete ? Math.Max(0, shop.Wallet.Runes - (runesBefore - runesPaid)) : 0), null);
    }

    /// <param name="onSuccess">Runs before the new state is shown.</param>
    private async Task<(ShopResponse? Shop, Error? Error)> SendAsync(
        Func<Task<Result<ShopResponse>>> request, CancellationToken cancellationToken, Action? onSuccess = null)
    {
        IsBusy = true;
        Changed?.Invoke();
        Result<ShopResponse> result;
        try
        {
            result = await request();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return (null, null);
        }
        catch (Exception exception)
        {
            result = Result<ShopResponse>.Fail(ErrorCode.Unknown, exception.Message);
        }
        finally
        {
            IsBusy = false;
        }

        if (result.IsSuccess)
        {
            onSuccess?.Invoke();
            Fill(result.Value);
        }
        // The shop on the screen is out of date, or it is not known whether the request arrived.
        else await ReadAsync(cancellationToken);
        if (!cancellationToken.IsCancellationRequested) Changed?.Invoke();
        return result.IsSuccess ? (result.Value, null) : (null, result.Error);
    }

    private async Task<Error?> ReadAsync(CancellationToken cancellationToken)
    {
        _refreshing = true;
        try
        {
            // The catalog does not change while the game runs.
            var catalogTask = _catalog is null ? loadout.GetCatalogAsync(cancellationToken) : null;
            var collectionTask = loadout.GetCollectionAsync(cancellationToken);
            var shopTask = economy.GetShopAsync(cancellationToken);
            await Task.WhenAll(catalogTask ?? Task.CompletedTask, collectionTask, shopTask);
            var catalog = catalogTask is null ? null : await catalogTask;
            var (collection, shop) = (await collectionTask, await shopTask);
            if ((catalog?.Error ?? collection.Error ?? shop.Error) is { } error) return error;

            _catalog ??= catalog!.Value;
            _ownedPawns = [.. collection.Value!.Pawns];
            _ownedCommanders = [.. collection.Value!.Commanders];
            Fill(shop.Value!);
            return null;
        }
        catch (Exception exception)
        {
            return new Error(ErrorCode.Unknown, exception.Message);
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void Fill(ShopResponse shop)
    {
        _shop = shop;
        _received = _time.GetTimestamp();
        Sets = [.. _catalog!.Sets.Select(set => new SetShelf(set, Places(set), shop.Sets.FirstOrDefault(offer => offer.Set == set.Id)))];
        Commanders = [.. _catalog.Commanders.Select(commander => new CommanderPlace(
            commander, _ownedCommanders.Contains(commander.Id), shop.Commanders.FirstOrDefault(offer => offer.Commander == commander.Id)))];
    }

    /// <summary>First the pawns in the game, then the ones with a name, then the empty places.</summary>
    private List<PawnPlace> Places(PawnSetDefinition set)
    {
        var places = set.Pawns.Select(Place).ToList();
        places.AddRange(set.ComingNameKeys.Select(name => new PawnPlace(null, name, false, null)));
        while (places.Count < PawnSetDefinition.Size) places.Add(new PawnPlace(null, null, false, null));
        return places;
    }

    private PawnPlace Place(PawnTypeId id)
    {
        var pawn = _catalog!.Pawns.FirstOrDefault(pawn => pawn.Id == id);
        var isOwned = _ownedPawns.Contains(id);
        return new PawnPlace(pawn, pawn?.NameKey, isOwned, isOwned ? null : _shop!.Pawns.FirstOrDefault(offer => offer.Pawn == id));
    }
}
