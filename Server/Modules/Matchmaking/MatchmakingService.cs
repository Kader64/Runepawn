using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

internal sealed class MatchmakingService(
    MatchQueue queue, ILoadoutService loadouts, IPlayerNotifier notifier, IServerEventBus events) : IMatchmakingService
{
    public async Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken)
    {
        // There is one queue. A new mode needs its own.
        if (request.Mode != GameMode.Duel1v1)
            return Result.Fail(ErrorCode.InvalidRequest, $"Unknown game mode {request.Mode}.");
        if (queue.TryBeginJoin(player) is { } refusal) return Result.Fail(refusal);

        var ready = false;
        try
        {
            var loadout = await loadouts.GetMatchLoadoutAsync(player, cancellationToken);
            if (!loadout.IsSuccess) return new Result(loadout.Error);

            // Sent before pairing, so that it always arrives before MatchReady.
            await notifier.SendAsync(player, new SearchStarted(request.Mode), cancellationToken);
            ready = true;
        }
        finally
        {
            if (!ready) queue.AbandonJoin(player);
        }

        // Not cancellable: the opponent is already paired and must get the match.
        if (queue.AddAndPair(player) is var (match, players))
            await events.PublishAsync(new MatchFound(match, players), CancellationToken.None);
        return Result.Ok;
    }

    public async Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken)
    {
        if (!queue.RemoveWaiting(player)) return Result.Fail(ErrorCode.NotInQueue);

        await notifier.SendAsync(player, new SearchCancelled(), cancellationToken);
        return Result.Ok;
    }

    // Not built yet, only the contract exists.
    public Task<LeavePenaltyResponse> GetLeavePenaltyAsync(PlayerId player, CancellationToken cancellationToken) =>
        Task.FromResult(new LeavePenaltyResponse(0, 0));
}
