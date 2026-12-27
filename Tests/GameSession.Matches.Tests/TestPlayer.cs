using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Xunit;

namespace Runepawn.Server.GameSession.Matches.Tests;

/// <summary>A guest who plays over REST and SignalR like the real client, and checks everything the server sends.</summary>
internal sealed class TestPlayer : IAsyncDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    private readonly HttpClient _http;
    private readonly AuthResponse _account;
    private readonly Random _random;
    private HubConnection? _hub;
    private Channel<ServerMessage> _messages = Channel.CreateUnbounded<ServerMessage>();

    private MatchId _match;
    private int _seat;
    private long _lastEvent;

    private TestPlayer(HttpClient http, AuthResponse account, int seed) => (_http, _account, _random) = (http, account, new Random(seed));

    public PlayerId Id => _account.Player;
    public int Seat => _seat;
    public int Returns { get; private set; }

    /// <summary>Number of actions after which the player loses the connection and comes back.</summary>
    public int? DisconnectEvery { get; init; }

    /// <summary>What the player searches for, a duel unless set.</summary>
    public JoinQueueRequest Search { get; init; } = new(GameMode.Duel1v1);

    public static async Task<TestPlayer> LogInAsync(Uri server, int seed, int? disconnectEvery = null, GameMode mode = GameMode.Duel1v1, int bots = 0)
    {
        var http = new HttpClient { BaseAddress = server };
        var login = new GuestLoginRequest(Guid.NewGuid(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        var response = await http.PostAsJsonAsync(ApiRoutes.GuestLogin, login, ContractsJson.Options);
        response.EnsureSuccessStatusCode();
        var account = (await response.Content.ReadFromJsonAsync<AuthResponse>(ContractsJson.Options))!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", account.AccessToken);
        return new TestPlayer(http, account, seed) { DisconnectEvery = disconnectEvery, Search = new JoinQueueRequest(mode, bots) };
    }

    public async Task FindMatchAsync()
    {
        await FindOpponentAsync();
        ServerMessage message;
        while ((message = await ReceiveAsync()) is SearchProgress progress)
            Assert.Contains(progress.Players, waiting => waiting.Player == Id);
        _match = Assert.IsType<MatchReady>(message).Match;
    }

    /// <summary>Only starts the search.</summary>
    public async Task FindOpponentAsync()
    {
        await ConnectAsync();
        // The players of a finished match are released a moment after they learn the result.
        while (await CallAsync(GameHub.JoinQueue, Search, ErrorCode.AlreadyInMatch) is not null)
            await Task.Delay(20);
        Assert.IsType<SearchStarted>(await ReceiveAsync());
    }

    /// <returns>How long the player must wait before the next search, <c>null</c> when it started.</returns>
    public async Task<int?> LeaveAndSearchAgainAsync()
    {
        await CallAsync(GameHub.LeaveMatch, new LeaveMatchRequest(_match));
        var refused = await CallAsync(GameHub.JoinQueue, new JoinQueueRequest(GameMode.Duel1v1), ErrorCode.SearchBlocked);
        return refused?.RetryAfterMs;
    }

    /// <summary>Starts another match against a bot, over the connection that is already open.</summary>
    /// <returns>The error or <c>null</c> on success.</returns>
    public async Task<Error?> PlayAgainstBotAsync()
    {
        if (await CallAsync(GameHub.JoinQueue, new JoinQueueRequest(GameMode.BotMatch, 1), ErrorCode.SearchBlocked) is { } error) return error;
        ServerMessage message;
        while ((message = await ReceiveAsync()) is not MatchReady) { }
        _match = ((MatchReady)message).Match;
        return null;
    }

    public async Task<LeavePenaltyResponse> GetLeavePenaltyAsync() =>
        (await _http.GetFromJsonAsync<LeavePenaltyResponse>(ApiRoutes.LeavePenalty, ContractsJson.Options))!;

    public async Task LeaveAsync() => await CallAsync(GameHub.LeaveMatch, new LeaveMatchRequest(_match));

    /// <summary>Joins the match and plays random moves to the end.</summary>
    /// <remarks>On a fast clock the time may run out just before an action arrives. The server then decides and the player goes on.</remarks>
    /// <returns><c>null</c> when the match ended while the player was disconnected.</returns>
    public async Task<MatchEnded?> PlayAsync()
    {
        var (_, prompt) = await JoinAsync();
        for (var actions = 1; ; actions++)
        {
            while (prompt is null)
            {
                if (await ReceiveAsync() is var message && message is MatchEnded ended) return ended;
                prompt = Read(message);
            }

            await CallAsync(GameHub.SubmitAction, new SubmitActionRequest(_match, prompt.ActionNumber, Choose(prompt)), ErrorCode.StaleAction);
            prompt = null;

            if (actions % DisconnectEvery != 0) continue;
            await DisconnectAsync();
            await ConnectAsync();
            (var joined, prompt) = await JoinAsync();
            if (!joined)
            {
                Assert.Null(await GetActiveMatchAsync());
                return null;
            }
            Returns++;
        }
    }

    /// <summary>Joins the match and only watches it to the end.</summary>
    public async Task<(MatchEnded Ended, IReadOnlyList<ServerMessage> Messages)> WatchAsync()
    {
        await JoinAsync();
        var messages = new List<ServerMessage>();
        while (true)
        {
            var message = await ReceiveAsync();
            messages.Add(message);
            if (message is MatchEnded ended) return (ended, messages);
            Read(message);
        }
    }

    public async Task<MatchId?> GetActiveMatchAsync() =>
        (await _http.GetFromJsonAsync<ActiveMatchResponse>(ApiRoutes.ActiveMatch, ContractsJson.Options))!.Match;

    public async Task DisconnectAsync()
    {
        if (_hub is not null) await _hub.DisposeAsync();
        _hub = null;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _http.Dispose();
    }

    private async Task ConnectAsync()
    {
        // Messages of an old connection must not mix with the new ones.
        var messages = _messages = Channel.CreateUnbounded<ServerMessage>();
        _hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_http.BaseAddress!, GameHub.Route),
                options => options.AccessTokenProvider = () => Task.FromResult<string?>(_account.AccessToken))
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions))
            .Build();
        _hub.On<ServerEnvelope>(GameHub.Receive, envelope => messages.Writer.TryWrite(envelope.Message));
        await _hub.StartAsync();
    }

    /// <returns>The error if it was the <paramref name="allowed"/> one, <c>null</c> on success.</returns>
    private async Task<Error?> CallAsync(string method, Message request, ErrorCode? allowed = null)
    {
        var reply = await _hub!.InvokeAsync<HubReply>(method, request).WaitAsync(Patience);
        Assert.True(reply.Error is null || reply.Error.Code == allowed, $"{method} {request}: {reply.Error}");
        return reply.Error;
    }

    /// <summary>The room is kept aside, because it can come between any other messages.</summary>
    private async Task<ServerMessage> ReceiveAsync()
    {
        while (true)
        {
            var message = await _messages.Reader.ReadAsync().AsTask().WaitAsync(Patience);
            if (message is not RoomChanged changed) return message;
            Room = changed.Room;
        }
    }

    /// <summary>The last known room.</summary>
    public Room? Room { get; private set; }

    /// <summary>Connects, unless it has been done, and calls a method that has to succeed.</summary>
    public async Task RoomCallAsync(string method, Message request)
    {
        if (_hub is null) await ConnectAsync();
        Assert.Null(await CallAsync(method, request));
    }

    /// <summary>Waits for a room in which something is true.</summary>
    public async Task WaitForRoomAsync(Func<Room, bool> condition)
    {
        while (Room is null || !condition(Room))
        {
            var message = await _messages.Reader.ReadAsync().AsTask().WaitAsync(Patience);
            if (message is RoomChanged changed) Room = changed.Room;
        }
    }

    public async Task WaitForReadyMatchAsync() => _match = Assert.IsType<MatchReady>(await ReceiveAsync()).Match;

    /// <returns><c>Joined</c> is <c>false</c> when the match has already ended.</returns>
    private async Task<(bool Joined, ActionPrompt? Prompt)> JoinAsync()
    {
        if (await CallAsync(GameHub.JoinMatch, new JoinMatchRequest(_match), ErrorCode.MatchAlreadyEnded) is not null)
            return (false, null);
        // The opponent may act just before the join, so an update can come first.
        while (true)
            if (await ReceiveAsync() is MatchSnapshot snapshot)
            {
                _seat = snapshot.Seats.Single(seat => seat.Player.Player == Id).Seat;
                _lastEvent = snapshot.LastEventNumber;
                Check(snapshot.View, snapshot.Prompt);
                return (true, snapshot.Prompt);
            }
    }

    private ActionPrompt? Read(ServerMessage message)
    {
        if (message is not MatchUpdate update) return null;
        Assert.Equal(_lastEvent + 1, update.FirstEventNumber);
        Assert.NotEmpty(update.Events);
        _lastEvent += update.Events.Count;
        Check(update.View, update.Prompt);
        return update.Prompt;
    }

    private void Check(GameView view, ActionPrompt? prompt)
    {
        Assert.Equal(_seat, view.ViewerSeat);
        if (prompt is not null) Assert.Equal(_seat, view.ActiveSeat);
    }

    private GameAction Choose(ActionPrompt prompt) => prompt.LegalActions[_random.Next(prompt.LegalActions.Count)].Action;
}
