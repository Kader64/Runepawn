using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.Network;

internal sealed class ProfileClient(SessionClient session) : IProfileClient
{
    public Task<Result<ProfileResponse>> GetProfileAsync(CancellationToken cancellationToken = default) =>
        SendAsync<ProfileResponse>(HttpMethod.Get, ApiRoutes.Profile, null, cancellationToken);

    public async Task<Result<ProfileResponse>> ChangeNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<ProfileResponse>(HttpMethod.Put, ApiRoutes.ProfileName, new ChangeNameRequest(name), cancellationToken);
        if (result.IsSuccess) await session.RenameAsync(result.Value.DisplayName);
        return result;
    }

    public Task<Result<StatisticsResponse>> GetStatisticsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<StatisticsResponse>(HttpMethod.Get, ApiRoutes.Statistics, null, cancellationToken);

    private Task<Result<T>> SendAsync<T>(HttpMethod method, string route, Message? body, CancellationToken cancellationToken)
        where T : class =>
        Task.Run(() => session.SendAsync<T>(method, route, body, cancellationToken), cancellationToken);
}
