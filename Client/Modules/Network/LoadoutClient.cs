using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Network;

internal sealed class LoadoutClient(SessionClient session) : ILoadoutClient
{
    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        SendAsync<CatalogResponse>(HttpMethod.Get, ApiRoutes.Catalog, null, cancellationToken);

    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) =>
        SendAsync<CollectionResponse>(HttpMethod.Get, ApiRoutes.Collection, null, cancellationToken);

    public Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default) =>
        SendAsync<LoadoutResponse>(HttpMethod.Get, ApiRoutes.Loadout, null, cancellationToken);

    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default) =>
        SendAsync<LoadoutResponse>(HttpMethod.Put, ApiRoutes.Loadout, new SaveLoadoutRequest(loadout, number), cancellationToken);

    private Task<Result<T>> SendAsync<T>(HttpMethod method, string route, Message? body, CancellationToken cancellationToken)
        where T : class =>
        Task.Run(() => session.SendAsync<T>(method, route, body, cancellationToken), cancellationToken);
}
