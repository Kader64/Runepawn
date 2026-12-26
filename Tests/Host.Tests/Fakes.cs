using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Server.Host.Tests;

/// <summary>Stands in for all modules. Records the calls as text and answers with <see cref="Error"/> when it is set.</summary>
internal sealed class FakeModules : IIdentityService, ILoadoutService, IEconomyService, IMatchmakingService, IRoomService, IGameSessionService, IStatisticsService
{
    public static readonly PlayerLoadout SavedLoadout = new([.. PawnTypes.Mvp.Take(4)], Commanders.Oracle);
    public static readonly ShopResponse Shop = new ShopResponse(new Wallet(500, 10), new PlayerLevel(1, 0, 200), [], [], [], [], null, 1000);
    public static readonly MatchId ActiveMatch = MatchId.New();

    public ConcurrentQueue<string> Calls { get; } = new();
    public Error? Error { get; set; }
    public Exception? Exception { get; set; }
    /// <summary>When set, <c>JoinQueue</c> waits for it.</summary>
    public Task JoinQueueGate { get; set; } = Task.CompletedTask;

    public void Register(IServiceCollection services) => services
        .AddSingleton<IIdentityService>(this)
        .AddSingleton<ILoadoutService>(this)
        .AddSingleton<IEconomyService>(this)
        .AddSingleton<IMatchmakingService>(this)
        .AddSingleton<IRoomService>(this)
        .AddSingleton<IGameSessionService>(this)
        .AddSingleton<IStatisticsService>(this);

    public Task<Result<AuthResponse>> LoginAsGuestAsync(GuestLoginRequest request, CancellationToken cancellationToken) =>
        Answer($"login {request.DeviceId}", new AuthResponse(PlayerId.New(), "Guest", "access", DateTimeOffset.UtcNow, "refresh"));

    public Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken) =>
        Answer($"refresh {request.RefreshToken}", new AuthResponse(PlayerId.New(), "Guest", "access", DateTimeOffset.UtcNow, "refresh"));

    public Task<Result> LogoutAsync(PlayerId player, LogoutRequest request, CancellationToken cancellationToken) =>
        Answer($"logout {player} {request.RefreshToken}");

    public Task<Result<ProfileResponse>> GetProfileAsync(PlayerId player, CancellationToken cancellationToken) =>
        Answer($"profile {player}", new ProfileResponse("Guest", DateTimeOffset.UnixEpoch, 0));

    public Task<Result<ProfileResponse>> ChangeNameAsync(PlayerId player, ChangeNameRequest request, CancellationToken cancellationToken) =>
        Answer($"name {player} {request.Name}", new ProfileResponse(request.Name, DateTimeOffset.UnixEpoch, 1000));

    public Task<Result<StatisticsResponse>> GetStatisticsAsync(PlayerId player, CancellationToken cancellationToken) =>
        Answer($"statistics {player}", new StatisticsResponse([], new BoardStatistics(0, 0, 0), null, null, null, []));

    public Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken) => Task.FromResult(new CatalogResponse([], [], []));

    public Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken) =>
        Answer($"collection {player}", new CollectionResponse(PawnTypes.Mvp, Commanders.Mvp));

    public Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken) =>
        Answer($"loadout {player}", new LoadoutResponse(SavedLoadout));

    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken) =>
        Answer($"save {player}", new LoadoutResponse(request.Loadout));

    public Task GrantAsync(
        PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The Host does not use this.");

    public Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The Host does not use this.");

    public MatchLoadout CreateBotLoadout() => throw new NotSupportedException("The Host does not use this.");

    public Task<Result<WalletResponse>> GetWalletAsync(PlayerId player, CancellationToken cancellationToken) =>
        Answer($"wallet {player}", new WalletResponse(Shop.Wallet, Shop.Level));

    public Task<Result<ShopResponse>> GetShopAsync(PlayerId player, CancellationToken cancellationToken) => Answer($"shop {player}", Shop);

    public Task<Result<ShopResponse>> BuyPawnAsync(PlayerId player, BuyPawnRequest request, CancellationToken cancellationToken) =>
        Answer($"buy {player} {request.Pawn} {request.Amount} {request.Currency}", Shop);

    public Task<Result<ShopResponse>> BuyCommanderAsync(PlayerId player, BuyCommanderRequest request, CancellationToken cancellationToken) =>
        Answer($"buy {player} {request.Commander} {request.Amount} {request.Currency}", Shop);

    public Task<Result<ShopResponse>> BuySetAsync(PlayerId player, BuySetRequest request, CancellationToken cancellationToken) =>
        Answer($"buy {player} {request.Set} {request.Runes}", Shop);

    public Task<Result<ShopResponse>> TakeGiftAsync(PlayerId player, CancellationToken cancellationToken) => Answer($"gift {player}", Shop);

    public async Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken)
    {
        await JoinQueueGate;
        return await Answer($"joinQueue {player} {request.Mode}");
    }

    public Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken) => Answer($"leaveQueue {player}");

    public Task<Result> StartNowAsync(PlayerId player, CancellationToken cancellationToken) => Answer($"startNow {player}");

    public Task<Result> CreateRoomAsync(PlayerId player, CancellationToken cancellationToken) => Answer("createRoom");
    public Task<Result> JoinRoomAsync(PlayerId player, JoinRoomRequest request, CancellationToken cancellationToken) => Answer($"joinRoom {request.Code}");
    public Task<Result> LeaveRoomAsync(PlayerId player, CancellationToken cancellationToken) => Answer("leaveRoom");
    public Task<Result> SetReadyAsync(PlayerId player, SetReadyRequest request, CancellationToken cancellationToken) => Answer($"setReady {request.Ready}");
    public Task<Result> SetBotsAsync(PlayerId player, SetRoomBotsRequest request, CancellationToken cancellationToken) => Answer($"setBots {request.Bots}");
    public Task<Result> RemovePlayerAsync(PlayerId player, RemoveFromRoomRequest request, CancellationToken cancellationToken) =>
        Answer($"removePlayer {request.Player}");
    public Task<Result> StartRoomAsync(PlayerId player, CancellationToken cancellationToken) => Answer("startRoom");

    public Task<Result> JoinMatchAsync(PlayerId player, JoinMatchRequest request, CancellationToken cancellationToken) =>
        Answer($"joinMatch {player} {request.Match}");

    public Task<Result> SubmitActionAsync(PlayerId player, SubmitActionRequest request, CancellationToken cancellationToken) =>
        Answer($"submitAction {player} {request.ActionNumber} {request.Action.GetType().Name}");

    public Task<Result> ConfirmPresenceAsync(PlayerId player, ConfirmPresenceRequest request, CancellationToken cancellationToken) =>
        Answer($"confirmPresence {player} {request.Match}");

    public Task<Result> LeaveMatchAsync(PlayerId player, LeaveMatchRequest request, CancellationToken cancellationToken) =>
        Answer($"leaveMatch {player} {request.Match}");

    public Task<LeavePenaltyResponse> GetLeavePenaltyAsync(PlayerId player, CancellationToken cancellationToken)
    {
        Calls.Enqueue($"leavePenalty {player}");
        return Task.FromResult(new LeavePenaltyResponse(90_000, 600_000));
    }

    public Task<ActiveMatchResponse> GetActiveMatchAsync(PlayerId player, CancellationToken cancellationToken)
    {
        Calls.Enqueue($"activeMatch {player}");
        return Task.FromResult(new ActiveMatchResponse(ActiveMatch));
    }

    private Task<Result> Answer(string call)
    {
        Calls.Enqueue(call);
        if (Exception is not null) throw Exception;
        return Task.FromResult(new Result(Error));
    }

    private Task<Result<T>> Answer<T>(string call, T value) where T : class
    {
        Calls.Enqueue(call);
        if (Exception is not null) throw Exception;
        return Task.FromResult(Error is null ? Result<T>.Ok(value) : Result<T>.Fail(Error.Code, Error.Detail));
    }
}
