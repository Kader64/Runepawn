using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Network;

internal sealed class EconomyClient(SessionClient session) : IEconomyClient
{
    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) =>
        SendAsync<WalletResponse>(HttpMethod.Get, ApiRoutes.Wallet, null, cancellationToken);

    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default) =>
        SendAsync<ShopResponse>(HttpMethod.Get, ApiRoutes.Shop, null, cancellationToken);

    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        SendAsync<ShopResponse>(HttpMethod.Post, ApiRoutes.BuyPawn, new BuyPawnRequest(pawn, currency, amount), cancellationToken);

    public Task<Result<ShopResponse>> BuyCommanderAsync(
        CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        SendAsync<ShopResponse>(HttpMethod.Post, ApiRoutes.BuyCommander, new BuyCommanderRequest(commander, currency, amount), cancellationToken);

    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) =>
        SendAsync<ShopResponse>(HttpMethod.Post, ApiRoutes.BuySet, new BuySetRequest(set, runes), cancellationToken);

    public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) =>
        SendAsync<ShopResponse>(HttpMethod.Post, ApiRoutes.TakeGift, new TakeGiftRequest(), cancellationToken);

    private Task<Result<T>> SendAsync<T>(HttpMethod method, string route, Message? body, CancellationToken cancellationToken)
        where T : class =>
        Task.Run(() => session.SendAsync<T>(method, route, body, cancellationToken), cancellationToken);
}
