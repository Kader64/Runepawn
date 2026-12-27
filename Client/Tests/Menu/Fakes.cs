using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.Menu;

/// <summary>Stands in for Network and the server. Set the errors to see how the menu reacts.</summary>
internal sealed class FakeServer(IClientEventBus events) : ISessionClient, ILoadoutClient, IEconomyClient, IMatchmakingClient, IRoomClient, IMatchClient
{
    public static readonly PlayerSummary Player = new(PlayerId.New(), "Raven Rider");

    /// <summary>Time of every reply. Zero answers at once.</summary>
    public TimeSpan Delay { get; init; }

    public ErrorCode? LoginError { get; set; }
    public ErrorCode? ActiveMatchError { get; set; }
    public ErrorCode? JoinError { get; set; }
    public ErrorCode? LeaveError { get; set; }
    public ErrorCode? LogoutError { get; set; }
    public MatchId? ActiveMatch { get; set; }
    public PlayerSummary? CurrentPlayer { get; set; }

    public int? JoinRetryAfterMs { get; set; }
    /// <summary>Penalty for leaving a match.</summary>
    public int BlockedForMs { get; set; }

    /// <summary>When set, replies to JoinQueue wait for this task.</summary>
    public Task? HoldJoin { get; set; }

    /// <summary>When set, no reply to GetLoadout, GetLeavePenalty and Logout comes until the caller gives up, like with a lost network.</summary>
    public bool IsSilent { get; set; }

    public int Joins { get; private set; }
    public (GameMode Mode, int Bots)? Joined { get; private set; }
    public int Leaves { get; private set; }

    public async Task<Result<PlayerSummary>> LoginAsGuestAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(Delay, CancellationToken.None);
        if (LoginError is { } error) return Result<PlayerSummary>.Fail(error);
        CurrentPlayer = Player;
        return Result<PlayerSummary>.Ok(Player);
    }

    public async Task<Result> LogoutAsync(CancellationToken cancellationToken = default)
    {
        await SilenceAsync(cancellationToken);
        if (LogoutError is null) CurrentPlayer = null;
        return Reply(LogoutError);
    }

    public async Task<Result<ActiveMatchResponse>> GetActiveMatchAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(Delay, CancellationToken.None);
        return ActiveMatchError is { } error
            ? Result<ActiveMatchResponse>.Fail(error)
            : Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(ActiveMatch));
    }

    public async Task<Result> JoinQueueAsync(GameMode mode, int bots = 0, CancellationToken cancellationToken = default)
    {
        Joins++;
        Joined = (mode, bots);
        await Task.Delay(Delay, CancellationToken.None);
        if (HoldJoin is not null) await HoldJoin;
        if (JoinError is null) events.Publish(new SearchStarted(mode));
        return JoinError is { } error ? new Result(new Runepawn.Contracts.Common.Error(error, RetryAfterMs: JoinRetryAfterMs)) : Result.Ok;
    }

    public Task<Result> LeaveQueueAsync(CancellationToken cancellationToken = default)
    {
        Leaves++;
        if (LeaveError is null) events.Publish(new SearchCancelled());
        return Task.FromResult(Reply(LeaveError));
    }

    public async Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default)
    {
        await SilenceAsync(cancellationToken);
        return Result<LoadoutResponse>.Ok(new LoadoutResponse(Loadout));
    }

    public PlayerLoadout Loadout { get; set; } = new([PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Jester, PawnTypes.Assassin], Commanders.Oracle);

    public Wallet Wallet { get; set; } = new(1250, 40);

    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result<WalletResponse>.Ok(new WalletResponse(Wallet, new PlayerLevel(1, 0, 200))));

    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result> JoinMatchAsync(MatchId match, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result> SubmitActionAsync(MatchId match, long actionNumber, GameAction action, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result> ConfirmPresenceAsync(MatchId match, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Task<Result> StartNowAsync(CancellationToken cancellationToken = default)
    {
        StartsNow++;
        return Task.FromResult(Reply(RoomError));
    }

    public Task<Result> CreateRoomAsync(CancellationToken cancellationToken = default) => ChangeRoomAsync("create", _ => OwnRoom());
    public Task<Result> JoinRoomAsync(string code, CancellationToken cancellationToken = default) =>
        ChangeRoomAsync($"join {code}", _ => OwnRoom() with { Code = code, Owner = Friend.Player, Members = [new(Friend, RoomMemberState.Ready), new(Player, RoomMemberState.NotReady)] });

    public Task<Result> LeaveRoomAsync(CancellationToken cancellationToken = default) => ChangeRoomAsync("leave", _ => null);
    public Task<Result> SetReadyAsync(bool ready, CancellationToken cancellationToken = default) => ChangeRoomAsync($"ready {ready}", room => room with
    {
        Members = [.. room.Members.Select(m => m.Player == Player ? m with { State = ready ? RoomMemberState.Ready : RoomMemberState.NotReady } : m)],
    });
    public Task<Result> SetBotsAsync(int bots, CancellationToken cancellationToken = default) => ChangeRoomAsync($"bots {bots}", room => room with { Bots = bots });
    public Task<Result> RemovePlayerAsync(PlayerId player, CancellationToken cancellationToken = default) =>
        ChangeRoomAsync("remove", room => room with { Members = [.. room.Members.Where(m => m.Player.Player != player)], CanStart = false });
    public Task<Result> StartRoomAsync(CancellationToken cancellationToken = default) => ChangeRoomAsync("start", room => room);

    public static readonly PlayerSummary Friend = new(PlayerId.New(), "Mira");

    /// <summary>What the player did with the room, in order.</summary>
    public List<string> RoomCalls { get; } = [];
    public ErrorCode? RoomError { get; set; }
    public Room? Room { get; private set; }
    public int StartsNow { get; private set; }

    public static Room OwnRoom() => new("K7MWQ4", Player.Player, [new(Player, RoomMemberState.Ready)], 0, false);

    /// <summary>Something changed in the room without the player.</summary>
    public void SendRoom(Room? room, RoomExit? exit = null)
    {
        Room = room;
        events.Publish(new RoomChanged(room, exit));
    }

    private Task<Result> ChangeRoomAsync(string call, Func<Room, Room?> change)
    {
        RoomCalls.Add(call);
        if (RoomError is null)
        {
            var room = change(Room ?? OwnRoom());
            SendRoom(room, room is null ? RoomExit.Left : null);
        }
        return Task.FromResult(Reply(RoomError));
    }

    public Task<Result> LeaveMatchAsync(MatchId match, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public async Task<Result<LeavePenaltyResponse>> GetLeavePenaltyAsync(CancellationToken cancellationToken = default)
    {
        await SilenceAsync(cancellationToken);
        return Result<LeavePenaltyResponse>.Ok(new LeavePenaltyResponse(BlockedForMs, 120_000));
    }

    private Task SilenceAsync(CancellationToken cancellationToken) =>
        IsSilent ? Task.Delay(Timeout.Infinite, cancellationToken) : Task.CompletedTask;

    private static Result Reply(ErrorCode? error) => error is { } code ? Result.Fail(code) : Result.Ok;
}

/// <summary>A clock that a test moves by hand.</summary>
internal sealed class ManualTime : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => _ticks;
    public void Advance(TimeSpan time) => _ticks += time.Ticks;
}
