using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

/// <summary>Requests about rooms. A block after leaving a match does not matter here: friends are not harmed by a player who leaves.</summary>
internal sealed class RoomService(
    Rooms rooms, MatchQueue queue, ILoadoutService loadouts, IPlayerDirectory directory, IServerEventBus events) : IRoomService
{
    public Task<Result> CreateRoomAsync(PlayerId player, CancellationToken cancellationToken) =>
        EnterAsync(player, rooms.Create, cancellationToken);

    public Task<Result> JoinRoomAsync(PlayerId player, JoinRoomRequest request, CancellationToken cancellationToken) =>
        EnterAsync(player, summary => rooms.Join(summary, request.Code), cancellationToken);

    public Task<Result> LeaveRoomAsync(PlayerId player, CancellationToken cancellationToken) => Reply(rooms.Leave(player));

    public async Task<Result> SetReadyAsync(PlayerId player, SetReadyRequest request, CancellationToken cancellationToken)
    {
        if (request.Ready && await loadouts.GetMatchLoadoutAsync(player, cancellationToken) is { IsSuccess: false } loadout)
            return new Result(loadout.Error);
        return await Reply(rooms.SetReady(player, request.Ready));
    }

    public Task<Result> SetBotsAsync(PlayerId player, SetRoomBotsRequest request, CancellationToken cancellationToken) =>
        Reply(rooms.SetBots(player, request.Bots));

    public Task<Result> RemovePlayerAsync(PlayerId player, RemoveFromRoomRequest request, CancellationToken cancellationToken) =>
        Reply(rooms.RemovePlayer(player, request.Player));

    public async Task<Result> StartRoomAsync(PlayerId player, CancellationToken cancellationToken)
    {
        if (rooms.FindPlayers(player, out var players) is { } refusal) return Result.Fail(refusal);

        // Somebody may have changed the loadout after saying that they are ready.
        var isComplete = true;
        foreach (var member in players)
        {
            var loadout = await loadouts.GetMatchLoadoutAsync(member, cancellationToken);
            if (loadout.IsSuccess) continue;
            if (member == player) return new Result(loadout.Error);
            rooms.SetReady(member, false);
            isComplete = false;
        }
        if (!isComplete) return Result.Fail(ErrorCode.RoomNotReady);

        if (rooms.Start(player, players, out var found) is { } error) return Result.Fail(error);
        // Not cancellable: the players are already marked as playing.
        await events.PublishAsync(found!, CancellationToken.None);
        return Result.Ok;
    }

    private async Task<Result> EnterAsync(PlayerId player, Func<PlayerSummary, ErrorCode?> enter, CancellationToken cancellationToken)
    {
        if (queue.TryBeginJoin(player) is { } refusal) return Result.Fail(refusal);
        try
        {
            var summary = await directory.FindAsync(player, cancellationToken)
                ?? throw new InvalidOperationException($"Player {player} does not exist.");
            return await Reply(enter(summary));
        }
        finally
        {
            queue.AbandonJoin(player);
        }
    }

    private static Task<Result> Reply(ErrorCode? error) => Task.FromResult(error is { } code ? Result.Fail(code) : Result.Ok);
}
