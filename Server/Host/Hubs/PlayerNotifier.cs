using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Host.Hubs;

/// <summary>Messages arrive in the order in which the sender awaits <see cref="SendAsync"/>.</summary>
internal sealed class PlayerNotifier(IHubContext<PlayerHub> hub) : IPlayerNotifier
{
    public Task SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken = default) =>
        hub.Clients.User(player.ToString()).SendAsync(GameHub.Receive, new ServerEnvelope(message), cancellationToken);
}
