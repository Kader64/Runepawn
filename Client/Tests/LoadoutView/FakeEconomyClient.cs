using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>A shop with the prices given by the test, in Crowns. Runes cost a tenth of it. Also used by <c>Tests/Client.Tests</c>.</summary>
internal sealed class FakeEconomyClient : IEconomyClient
{
    public Dictionary<PawnTypeId, int> Prices { get; } = [];
    public Dictionary<CommanderId, int> CommanderPrices { get; } = [];
    public Wallet Wallet { get; set; } = new(0, 0);
    public ErrorCode? Failure { get; set; }
    /// <summary>When set, a purchase waits for this task.</summary>
    public Task? PurchaseGate { get; set; }
    /// <summary>Runes that come with the next purchase, as for a completed set.</summary>
    public int SetReward { get; set; }
    public int Requests { get; private set; }
    public int Purchases { get; private set; }

    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default)
    {
        Requests++;
        return Task.FromResult(Failure is { } code ? Result<ShopResponse>.Fail(code) : Result<ShopResponse>.Ok(Shop()));
    }

    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        BuyAsync(Prices, pawn, currency, amount);

    public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        BuyAsync(CommanderPrices, commander, currency, amount);

    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    private async Task<Result<ShopResponse>> BuyAsync<TId>(Dictionary<TId, int> prices, TId id, Currency currency, int amount) where TId : notnull
    {
        Purchases++;
        if (PurchaseGate is { } gate) await gate;
        if (Failure is { } code) return Result<ShopResponse>.Fail(code);
        var isCrowns = currency == Currency.Crowns;
        if (amount != (isCrowns ? prices[id] : prices[id] / 10)) return Result<ShopResponse>.Fail(ErrorCode.PriceChanged);
        if (amount > (isCrowns ? Wallet.Crowns : Wallet.Runes)) return Result<ShopResponse>.Fail(ErrorCode.NotEnoughCurrency);
        Wallet = isCrowns ? Wallet with { Crowns = Wallet.Crowns - amount } : Wallet with { Runes = Wallet.Runes - amount };
        Wallet = Wallet with { Runes = Wallet.Runes + SetReward };
        prices.Remove(id);
        return Result<ShopResponse>.Ok(Shop());
    }

    private ShopResponse Shop() => new(
        Wallet, new PlayerLevel(1, 0, 200),
        [.. Prices.Select(price => new PawnOffer(price.Key, new Price(price.Value, price.Value / 10)))],
        [.. CommanderPrices.Select(price => new CommanderOffer(price.Key, new Price(price.Value, price.Value / 10)))],
        [], [], null, 0);
}
