using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Economy;

internal sealed class EconomyService(
    EconomyDatabase database, EconomyBalance balance, ILoadoutService loadouts, TimeProvider clock) : IEconomyService
{
    public async Task<Result<WalletResponse>> GetWalletAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        await DeliverAsync(player, cancellationToken);
        await using var change = await database.OpenAsync(player, cancellationToken);
        var account = change.Account;
        // Saves a new account.
        await change.CommitAsync(cancellationToken);
        return Result<WalletResponse>.Ok(new WalletResponse(account.Wallet, account.LevelIn(balance)));
    }

    public async Task<Result<ShopResponse>> GetShopAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        await DeliverAsync(player, cancellationToken);
        var (catalog, owned) = await GetItemsAsync(player, cancellationToken);
        if (owned.Error is { } error) return Result<ShopResponse>.Fail(error.Code, error.Detail);

        await using var change = await OpenTodayAsync(player, cancellationToken);
        var account = change.Account;
        foreach (var set in catalog.Sets.Where(set => set.Pawns.Count == PawnSetDefinition.Size && set.Pawns.All(owned.Value!.Pawns.Contains)))
            if (await change.TryAddCompleteSetAsync(set.Id, cancellationToken)) account.Runes += balance.Shop.CompleteSetRunes;

        var offers = Offers.For(account, catalog, owned.Value!, balance);
        await change.CommitAsync(cancellationToken);

        var now = clock.GetUtcNow();
        return Result<ShopResponse>.Ok(new ShopResponse(
            account.Wallet, account.LevelIn(balance), offers.Pawns, offers.Commanders, offers.Sets, offers.Today,
            account.HasTakenGift ? null : balance.Shop.GiftCrowns,
            (int)(now.UtcDateTime.Date.AddDays(1) - now.UtcDateTime).TotalMilliseconds));
    }

    public Task<Result<ShopResponse>> BuyPawnAsync(PlayerId player, BuyPawnRequest request, CancellationToken cancellationToken = default) =>
        BuyAsync(player, new Items([request.Pawn], []), request.Currency, request.Amount,
            offers => PriceIn(offers.Pawns.FirstOrDefault(offer => offer.Pawn == request.Pawn)?.Price, request.Currency), cancellationToken);

    public Task<Result<ShopResponse>> BuyCommanderAsync(
        PlayerId player, BuyCommanderRequest request, CancellationToken cancellationToken = default) =>
        BuyAsync(player, new Items([], [request.Commander]), request.Currency, request.Amount,
            offers => PriceIn(offers.Commanders.FirstOrDefault(offer => offer.Commander == request.Commander)?.Price, request.Currency),
            cancellationToken);

    public async Task<Result<ShopResponse>> BuySetAsync(PlayerId player, BuySetRequest request, CancellationToken cancellationToken = default)
    {
        await DeliverAsync(player, cancellationToken);
        var (catalog, owned) = await GetItemsAsync(player, cancellationToken);
        if (owned.Error is { } error) return Result<ShopResponse>.Fail(error.Code, error.Detail);

        PawnTypeId[] missing = [.. catalog.Sets.FirstOrDefault(set => set.Id == request.Set)?.Pawns.Except(owned.Value!.Pawns) ?? []];
        return await BuyAsync(player, new Items(missing, []), Currency.Runes, request.Runes,
            offers => offers.Sets.FirstOrDefault(offer => offer.Set == request.Set)?.Runes, cancellationToken);
    }

    public async Task<Result<ShopResponse>> TakeGiftAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        await using (var change = await OpenTodayAsync(player, cancellationToken))
        {
            if (change.Account.HasTakenGift) return Result<ShopResponse>.Fail(ErrorCode.GiftAlreadyTaken);
            change.Account.HasTakenGift = true;
            change.Account.Crowns += balance.Shop.GiftCrowns;
            await change.CommitAsync(cancellationToken);
        }
        return await GetShopAsync(player, cancellationToken);
    }

    /// <param name="findPrice">Returns <c>null</c> when the items are not offered.</param>
    private async Task<Result<ShopResponse>> BuyAsync(
        PlayerId player, Items items, Currency currency, int amount, Func<Offers, int?> findPrice, CancellationToken cancellationToken)
    {
        await DeliverAsync(player, cancellationToken);
        var (catalog, owned) = await GetItemsAsync(player, cancellationToken);
        if (owned.Error is { } error) return Result<ShopResponse>.Fail(error.Code, error.Detail);

        await using (var change = await OpenTodayAsync(player, cancellationToken))
        {
            if (findPrice(Offers.For(change.Account, catalog, owned.Value!, balance)) is not { } price)
                return Result<ShopResponse>.Fail(
                    items.Pawns.Any(owned.Value!.Pawns.Contains) || items.Commanders.Any(owned.Value!.Commanders.Contains)
                        ? ErrorCode.AlreadyOwned : ErrorCode.NotForSale);
            if (price != amount) return Result<ShopResponse>.Fail(ErrorCode.PriceChanged, $"The price is {price}, not {amount}.");
            if (!change.Account.TryPay(currency, price)) return Result<ShopResponse>.Fail(ErrorCode.NotEnoughCurrency);
            // Another request of the same player could have bought it after the collection was read.
            if (!await change.TryAddPurchaseAsync(items, currency, price, clock.GetUtcNow(), cancellationToken))
                return Result<ShopResponse>.Fail(ErrorCode.AlreadyOwned);
            await change.CommitAsync(cancellationToken);
        }
        return await GetShopAsync(player, cancellationToken);
    }

    /// <summary>
    /// Gives the player what they have paid for. Payment and items are in two modules, so there is no common transaction: when
    /// the server stops in between, the next request of the player finishes the delivery.
    /// </summary>
    private async Task DeliverAsync(PlayerId player, CancellationToken cancellationToken)
    {
        var bought = await database.FindUndeliveredAsync(player, cancellationToken);
        if (bought.Count == 0) return;

        await loadouts.GrantAsync(player, bought.Pawns, bought.Commanders, cancellationToken);
        await database.MarkDeliveredAsync(player, bought, cancellationToken);
    }

    private async Task<(CatalogResponse Catalog, Result<CollectionResponse> Owned)> GetItemsAsync(PlayerId player, CancellationToken cancellationToken) =>
        (await loadouts.GetCatalogAsync(cancellationToken), await loadouts.GetCollectionAsync(player, cancellationToken));

    private async Task<AccountChange> OpenTodayAsync(PlayerId player, CancellationToken cancellationToken)
    {
        var change = await database.OpenAsync(player, cancellationToken);
        change.Account.StartDay(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        return change;
    }

    private static int? PriceIn(Price? price, Currency currency) => currency switch
    {
        Currency.Crowns => price?.Crowns,
        Currency.Runes => price?.Runes,
        _ => null,
    };
}
