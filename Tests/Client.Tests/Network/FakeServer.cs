using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.Network;

/// <summary>
/// A real HTTP and SignalR server with scripted answers. <see cref="StopAsync"/> and <see cref="StartAsync"/> imitate losing
/// the network: the address stays the same and so does the state.
/// </summary>
internal sealed class FakeServer : IAsyncDisposable
{
    public static readonly PlayerId Player = PlayerId.New();

    private readonly ConcurrentDictionary<string, HubCallerContext> _connections = new();
    private WebApplication? _app;
    private int _tokens;

    public Uri Url { get; private set; } = new("http://127.0.0.1:0");
    public ConcurrentQueue<string> Calls { get; } = new();
    public ConcurrentQueue<GuestLoginRequest> Logins { get; } = new();

    // What the server accepts and answers.
    public volatile string? AccessToken;
    public volatile string? RefreshToken;
    public ErrorCode? LoginError { get; set; }
    public ErrorCode? HubError { get; set; }
    public ErrorCode? JoinMatchError { get; set; }
    public MatchId? ActiveMatch { get; set; }
    /// <summary>The next refresh is done on the server, but the client gets no answer.</summary>
    public bool LoseNextRefreshReply { get; set; }
    /// <summary>Used by the next <see cref="StartAsync"/>.</summary>
    public TimeSpan PingInterval { get; set; } = TimeSpan.FromMilliseconds(200);
    /// <summary>Hub calls wait for it, like on a network that silently stopped delivering.</summary>
    public Task HubGate { get; set; } = Task.CompletedTask;

    public static async Task<FakeServer> CreateAsync()
    {
        var server = new FakeServer();
        await server.StartAsync();
        return server;
    }

    public async Task StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls(Url.ToString());
        builder.Services.AddSingleton(this);
        builder.Services.ConfigureHttpJsonOptions(options => ContractsJson.Configure(options.SerializerOptions));
        builder.Services.AddSignalR(options => options.KeepAliveInterval = PingInterval)
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions));

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            var token = context.Request.Headers.Authorization.ToString().Replace("Bearer ", "");
            if (token == "") token = context.Request.Query["access_token"].ToString();
            var anonymous = context.Request.Path.Value is ApiRoutes.GuestLogin or ApiRoutes.Refresh;
            if (anonymous || token == AccessToken) await next();
            else await Fail(ErrorCode.Unauthorized, 401).ExecuteAsync(context);
        });

        app.MapPost(ApiRoutes.GuestLogin, (GuestLoginRequest request) =>
        {
            Calls.Enqueue("login");
            Logins.Enqueue(request);
            return LoginError is { } error ? Fail(error, 401) : Results.Ok(IssueTokens());
        });
        app.MapPost(ApiRoutes.Refresh, (RefreshTokenRequest request, HttpContext context) =>
        {
            Calls.Enqueue("refresh");
            if (request.RefreshToken != RefreshToken) return Fail(ErrorCode.InvalidRefreshToken, 401);
            var auth = IssueTokens();
            if (!LoseNextRefreshReply) return Results.Ok(auth);
            LoseNextRefreshReply = false;
            context.Abort();
            return Results.Empty;
        });
        app.MapPost(ApiRoutes.Logout, (LogoutRequest request) =>
        {
            Calls.Enqueue($"logout {request.RefreshToken}");
            return Results.NoContent();
        });
        app.MapGet(ApiRoutes.Catalog, () => new CatalogResponse([], [], []));
        app.MapGet(ApiRoutes.Collection, () => new CollectionResponse(PawnTypes.Mvp, Commanders.Mvp));
        app.MapGet(ApiRoutes.Loadout, () => new LoadoutResponse(new([.. PawnTypes.Mvp.Take(4)], Commanders.Oracle)));
        app.MapPut(ApiRoutes.Loadout, (SaveLoadoutRequest request) => request.Loadout.Pawns.Count == 4
            ? Results.Ok(new LoadoutResponse(request.Loadout))
            : Fail(ErrorCode.LoadoutIncomplete, 409));
        app.MapPut(ApiRoutes.ProfileName, (ChangeNameRequest request) => request.Name.Length >= ChangeNameRequest.MinLength
            ? Results.Ok(new ProfileResponse(request.Name, DateTimeOffset.UtcNow, 1000))
            : Fail(ErrorCode.InvalidName, 400));
        app.MapGet(ApiRoutes.ActiveMatch, () => new ActiveMatchResponse(ActiveMatch));
        app.MapGet(ApiRoutes.LeavePenalty, () => new LeavePenaltyResponse(90_000, 600_000));
        app.MapHub<FakeHub>(GameHub.Route);

        await app.StartAsync();
        Url = new Uri(app.Urls.Single());
        _app = app;
    }

    public async Task StopAsync()
    {
        DropConnections();
        if (_app is { } app)
        {
            _app = null;
            await app.DisposeAsync();
        }
    }

    public void DropConnections()
    {
        foreach (var connection in _connections.Values) connection.Abort();
    }

    public Task SendAsync(ServerMessage message) =>
        _app!.Services.GetRequiredService<IHubContext<FakeHub>>().Clients.All.SendAsync(GameHub.Receive, new ServerEnvelope(message));

    public int CountCalls(string call) => Calls.Count(c => c == call);

    public async ValueTask DisposeAsync() => await StopAsync();

    public static MatchSnapshot Snapshot(MatchId match) => new(
        match, [], new GameView(0, 0, 1, TurnPhase.BeforeRoll, null, [], [], []), 0, 20_000, null);

    private AuthResponse IssueTokens()
    {
        var number = Interlocked.Increment(ref _tokens);
        (AccessToken, RefreshToken) = ($"access{number}", $"refresh{number}");
        return new AuthResponse(Player, "Guest", AccessToken, DateTimeOffset.UtcNow, RefreshToken);
    }

    private static IResult Fail(ErrorCode code, int status) =>
        Results.Json(new ErrorResponse(new Error(code)), statusCode: status);

    public sealed class FakeHub(FakeServer server) : Hub
    {
        public override Task OnConnectedAsync()
        {
            server.Calls.Enqueue("connect");
            server._connections[Context.ConnectionId] = Context;
            return Task.CompletedTask;
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            server._connections.TryRemove(Context.ConnectionId, out _);
            server.Calls.Enqueue("disconnect");
            return Task.CompletedTask;
        }

        public async Task<HubReply> JoinQueue(JoinQueueRequest request)
        {
            if (await ReplyAsync("joinQueue") is { Error: not null } refused) return refused;
            await Clients.Caller.SendAsync(GameHub.Receive, new ServerEnvelope(new SearchStarted(request.Mode)));
            return new HubReply((Error?)null);
        }

        public async Task<HubReply> LeaveQueue(LeaveQueueRequest _)
        {
            if (await ReplyAsync("leaveQueue") is { Error: not null } refused) return refused;
            await Clients.Caller.SendAsync(GameHub.Receive, new ServerEnvelope(new SearchCancelled()));
            return new HubReply((Error?)null);
        }

        public async Task<HubReply> JoinMatch(JoinMatchRequest request)
        {
            var reply = await ReplyAsync($"joinMatch {request.Match}");
            if (server.JoinMatchError is { } error) return new HubReply(new Error(error));
            await Clients.Caller.SendAsync(GameHub.Receive, new ServerEnvelope(Snapshot(request.Match)));
            return reply;
        }

        public Task<HubReply> SubmitAction(SubmitActionRequest request) =>
            ReplyAsync($"submitAction {request.ActionNumber} {request.Action.GetType().Name}");

        public Task<HubReply> StartNow(StartNowRequest _) => ReplyAsync("startNow");
        public Task<HubReply> CreateRoom(CreateRoomRequest _) => ReplyAsync("createRoom");
        public Task<HubReply> JoinRoom(JoinRoomRequest request) => ReplyAsync($"joinRoom {request.Code}");
        public Task<HubReply> LeaveRoom(LeaveRoomRequest _) => ReplyAsync("leaveRoom");
        public Task<HubReply> SetReady(SetReadyRequest request) => ReplyAsync($"setReady {request.Ready}");
        public Task<HubReply> SetRoomBots(SetRoomBotsRequest request) => ReplyAsync($"setRoomBots {request.Bots}");
        public Task<HubReply> RemoveFromRoom(RemoveFromRoomRequest request) => ReplyAsync($"removeFromRoom {request.Player}");
        public Task<HubReply> StartRoom(StartRoomRequest _) => ReplyAsync("startRoom");
        public Task<HubReply> ConfirmPresence(ConfirmPresenceRequest _) => ReplyAsync("confirmPresence");
        public Task<HubReply> LeaveMatch(LeaveMatchRequest request) => ReplyAsync($"leaveMatch {request.Match}");

        private async Task<HubReply> ReplyAsync(string call)
        {
            server.Calls.Enqueue(call);
            await server.HubGate;
            return new HubReply(server.HubError is { } error ? new Error(error) : null);
        }
    }
}
