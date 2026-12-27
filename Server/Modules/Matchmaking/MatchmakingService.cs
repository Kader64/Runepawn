using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

internal sealed class MatchmakingService(
    MatchQueue queue, Rooms rooms, LeaveHistory leaves, LeavePenalty penalty, ILoadoutService loadouts, IPlayerDirectory directory,
    IPlayerNotifier notifier, IServerEventBus events, TimeProvider clock) : IMatchmakingService
{
    public async Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken)
    {
        if (!MatchQueue.Knows(request.Mode)) return Result.Fail(ErrorCode.InvalidRequest, $"Unknown game mode {request.Mode}.");
        if (request.Mode == GameMode.BotMatch ? request.Bots is < 1 or > JoinQueueRequest.MaxBots : request.Bots != 0)
            return Result.Fail(ErrorCode.InvalidRequest, $"{request.Mode} cannot have {request.Bots} bots.");
        if (queue.TryBeginJoin(player) is { } refusal) return Result.Fail(refusal);

        PlayerSummary? summary = null;
        var ready = false;
        try
        {
            if (rooms.Contains(player)) return Result.Fail(ErrorCode.AlreadyInRoom);

            // The penalty protects other players, so matches against bots stay open.
            if (request.Mode != GameMode.BotMatch)
            {
                var blocked = penalty.TimeLeft(await leaves.FindAsync(player, cancellationToken), clock.GetUtcNow());
                if (blocked > TimeSpan.Zero)
                    return new Result(new Error(ErrorCode.SearchBlocked, "The player left a match.", Milliseconds(blocked)));
            }

            var loadout = await loadouts.GetMatchLoadoutAsync(player, cancellationToken);
            if (!loadout.IsSuccess) return new Result(loadout.Error);

            summary = await directory.FindAsync(player, cancellationToken)
                ?? throw new InvalidOperationException($"Player {player} does not exist.");

            // Sent before pairing, so that it always arrives before MatchReady.
            await notifier.SendAsync(player, new SearchStarted(request.Mode), cancellationToken);
            ready = true;
        }
        finally
        {
            if (!ready) queue.AbandonJoin(player);
        }

        // Not cancellable: the others are already paired and must get the match.
        if (queue.AddAndPair(summary, request) is { } found) await events.PublishAsync(found, CancellationToken.None);
        return Result.Ok;
    }

    public async Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken)
    {
        if (!queue.RemoveWaiting(player)) return Result.Fail(ErrorCode.NotInQueue);

        await notifier.SendAsync(player, new SearchCancelled(), cancellationToken);
        return Result.Ok;
    }

    public Task<Result> StartNowAsync(PlayerId player, CancellationToken cancellationToken) =>
        Task.FromResult(queue.AgreeToStart(player) is { } refusal ? Result.Fail(refusal) : Result.Ok);

    public async Task<LeavePenaltyResponse> GetLeavePenaltyAsync(PlayerId player, CancellationToken cancellationToken)
    {
        var history = await leaves.FindAsync(player, cancellationToken);
        var now = clock.GetUtcNow();
        return new LeavePenaltyResponse(Milliseconds(penalty.TimeLeft(history, now)), Milliseconds(penalty.Next(history, now)));
    }

    /// <summary>Rounded up, so that a player who waits this long is not refused again.</summary>
    private static int Milliseconds(TimeSpan time) => (int)Math.Ceiling(time.TotalMilliseconds);
}
