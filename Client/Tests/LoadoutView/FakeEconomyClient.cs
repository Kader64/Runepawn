using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>A shop with the prices given by the test. Also used by <c>Tests/Client.Tests</c>.</summary>
internal sealed class FakeEconomyClient : IEconomyClient
{
    public Dictionary<PawnTypeId, int> Prices { get; } = [];
    public ErrorCode? Failure { get; set; }
    public int Requests { get; private set; }

    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default)
    {
        Requests++;
        return Task.FromResult(Failure is { } code
            ? Result<ShopResponse>.Fail(code)
            : Result<ShopResponse>.Ok(new ShopResponse(
                new Wallet(0, 0), new PlayerLevel(1, 0, 200), [.. Prices.Select(price => new PawnOffer(price.Key, new Price(price.Value, price.Value / 10)))], [], [], [], null, 0)));
    }

    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
