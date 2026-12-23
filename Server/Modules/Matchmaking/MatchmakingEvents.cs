using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

internal sealed class MatchmakingEvents(MatchQueue queue, IPlayerNotifier notifier) :
    IServerEventHandler<PlayerDisconnected>, IServerEventHandler<MatchCreationFailed>, IServerEventHandler<MatchCompleted>
{
    public async Task HandleAsync(PlayerDisconnected serverEvent, CancellationToken cancellationToken)
    {
        // Usually nobody receives this. But a player who reconnected and joined again before this event was handled
        // would otherwise wait forever, outside the queue.
        if (queue.RemoveWaiting(serverEvent.Player))
            await notifier.SendAsync(serverEvent.Player,
                new SearchFailed(new Error(ErrorCode.Unknown, "The connection was lost during the search.")), cancellationToken);
    }

    public async Task HandleAsync(MatchCreationFailed serverEvent, CancellationToken cancellationToken)
    {
        foreach (var player in queue.EndMatch(serverEvent.Match, serverEvent.Players))
            await notifier.SendAsync(player, new SearchFailed(serverEvent.Error), cancellationToken);
    }

    public Task HandleAsync(MatchCompleted serverEvent, CancellationToken cancellationToken)
    {
        queue.EndMatch(serverEvent.Match, serverEvent.Players);
        return Task.CompletedTask;
    }
}
