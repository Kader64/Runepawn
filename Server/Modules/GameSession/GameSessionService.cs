using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;

namespace Runepawn.Server.GameSession;

internal sealed class GameSessionService(LiveMatches matches, MatchResults results) : IGameSessionService
{
    public Task<Result> JoinMatchAsync(PlayerId player, JoinMatchRequest request, CancellationToken cancellationToken) =>
        RunAsync(player, request.Match, (flow, now) => flow.Join(player, now), cancellationToken);

    public Task<Result> SubmitActionAsync(PlayerId player, SubmitActionRequest request, CancellationToken cancellationToken) =>
        RunAsync(player, request.Match, (flow, now) => flow.Submit(player, request.ActionNumber, request.Action, now), cancellationToken);

    public Task<Result> ConfirmPresenceAsync(PlayerId player, ConfirmPresenceRequest request, CancellationToken cancellationToken) =>
        RunAsync(player, request.Match, (flow, now) => flow.ConfirmPresence(player, now), cancellationToken);

    // Not built yet, only the contract exists.
    public Task<Result> LeaveMatchAsync(PlayerId player, LeaveMatchRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Fail(ErrorCode.ServerUnavailable));

    public Task<ActiveMatchResponse> GetActiveMatchAsync(PlayerId player, CancellationToken cancellationToken) =>
        Task.FromResult(new ActiveMatchResponse(matches.FindActive(player)));

    private async Task<Result> RunAsync(
        PlayerId player, MatchId id, Func<MatchFlow, TimeSpan, Result> call, CancellationToken cancellationToken)
    {
        if (matches.Find(id) is { } match) return match.Run(call);

        var players = await results.FindPlayersAsync(id, cancellationToken);
        return Result.Fail(players is null ? ErrorCode.MatchNotFound
            : players.Contains(player) ? ErrorCode.MatchAlreadyEnded
            : ErrorCode.NotMatchParticipant);
    }
}
