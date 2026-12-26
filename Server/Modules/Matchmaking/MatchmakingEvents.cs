using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

internal sealed class MatchmakingEvents(MatchQueue queue, Rooms rooms, IPlayerNotifier notifier, LeaveHistory leaves) :
    IServerEventHandler<PlayerConnected>, IServerEventHandler<PlayerDisconnected>, IServerEventHandler<MatchCreationFailed>, IServerEventHandler<MatchCompleted>,
    IServerEventHandler<PlayerLeftMatch>
{
    public Task HandleAsync(PlayerConnected serverEvent, CancellationToken cancellationToken)
    {
        rooms.Connect(serverEvent.Player);
        return Task.CompletedTask;
    }

    public async Task HandleAsync(PlayerDisconnected serverEvent, CancellationToken cancellationToken)
    {
        rooms.Disconnect(serverEvent.Player);
        // Usually nobody receives this. But a player who reconnected and joined again before this event was handled
        // would otherwise wait forever, outside the queue.
        if (queue.RemoveWaiting(serverEvent.Player))
            await notifier.SendAsync(serverEvent.Player,
                new SearchFailed(new Error(ErrorCode.Unknown, "The connection was lost during the search.")), cancellationToken);
    }

    public async Task HandleAsync(MatchCreationFailed serverEvent, CancellationToken cancellationToken)
    {
        var players = queue.EndMatch(serverEvent.Match, serverEvent.Players);
        rooms.Return(players);
        foreach (var player in players)
            await notifier.SendAsync(player, new SearchFailed(serverEvent.Error), cancellationToken);
    }

    public async Task HandleAsync(PlayerLeftMatch serverEvent, CancellationToken cancellationToken)
    {
        try
        {
            if (serverEvent is { HasFinished: false, AgainstPlayers: true, Mode: not GameMode.Friends })
                await leaves.AddAsync(serverEvent.Player, serverEvent.Match, serverEvent.LeftAt, cancellationToken);
        }
        finally
        {
            // Last, so that the player cannot search before the penalty counts, and always, so that they are not stuck.
            rooms.Return(queue.EndMatch(serverEvent.Match, [serverEvent.Player]));
        }
    }

    public Task HandleAsync(MatchCompleted serverEvent, CancellationToken cancellationToken)
    {
        rooms.Return(queue.EndMatch(serverEvent.Match, serverEvent.Players));
        return Task.CompletedTask;
    }
}
