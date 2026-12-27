using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Xunit;

namespace Runepawn.Server.Host.Tests;

public sealed class HubTests : IAsyncLifetime
{
    private readonly FakeModules _modules = new();
    private readonly PlayerId _player = PlayerId.New();
    private TestServer _server = null!;

    public async Task InitializeAsync() => _server = await TestServer.StartAsync(services =>
    {
        _modules.Register(services);
        services.AddSingleton<IServerEventHandler<PlayerDisconnected>>(new DisconnectRecorder(_modules));
    });

    public async Task DisposeAsync() => await _server.DisposeAsync();

    [Fact]
    public async Task Connection_without_a_token_is_rejected()
    {
        await using var connection = _server.CreateConnection(null);

        await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
    }

    [Fact]
    public async Task Every_hub_method_reaches_its_module()
    {
        await using var connection = await _server.ConnectAsync(_player);
        var match = MatchId.New();

        foreach (var (method, request) in new (string, object)[]
        {
            (GameHub.JoinQueue, new JoinQueueRequest(GameMode.Duel1v1)),
            (GameHub.LeaveQueue, new LeaveQueueRequest()),
            (GameHub.StartNow, new StartNowRequest()),
            (GameHub.CreateRoom, new CreateRoomRequest()),
            (GameHub.JoinRoom, new JoinRoomRequest("K7MPXQ")),
            (GameHub.LeaveRoom, new LeaveRoomRequest()),
            (GameHub.SetReady, new SetReadyRequest(true)),
            (GameHub.SetRoomBots, new SetRoomBotsRequest(2)),
            (GameHub.RemoveFromRoom, new RemoveFromRoomRequest(_player)),
            (GameHub.StartRoom, new StartRoomRequest()),
            (GameHub.JoinMatch, new JoinMatchRequest(match)),
            (GameHub.SubmitAction, new SubmitActionRequest(match, 7, new RollDice())),
            (GameHub.ConfirmPresence, new ConfirmPresenceRequest(match)),
            (GameHub.LeaveMatch, new LeaveMatchRequest(match)),
        })
            Assert.Null((await connection.InvokeAsync<HubReply>(method, request)).Error);

        Assert.Equal(
        [
            $"joinQueue {_player} Duel1v1", $"leaveQueue {_player}", $"startNow {_player}",
            "createRoom", "joinRoom K7MPXQ", "leaveRoom", "setReady True", "setBots 2", $"removePlayer {_player}", "startRoom",
            $"joinMatch {_player} {match}",
            $"submitAction {_player} 7 RollDice", $"confirmPresence {_player} {match}", $"leaveMatch {_player} {match}",
        ], _modules.Calls);
    }

    [Fact]
    public async Task Module_error_comes_back_in_the_reply()
    {
        _modules.Error = new Error(ErrorCode.AlreadyInQueue);
        await using var connection = await _server.ConnectAsync(_player);

        Assert.Equal(ErrorCode.AlreadyInQueue, (await JoinQueueAsync(connection)).Error?.Code);
    }

    [Fact]
    public async Task Exception_becomes_a_reply_without_details_and_keeps_the_connection()
    {
        _modules.Exception = new InvalidOperationException("secret detail");
        await using var connection = await _server.ConnectAsync(_player);

        Assert.Equal(new Error(ErrorCode.Unknown), (await JoinQueueAsync(connection)).Error);

        _modules.Exception = null;
        Assert.Null((await JoinQueueAsync(connection)).Error);
    }

    [Fact]
    public async Task Unsupported_version_is_rejected()
    {
        await using var connection = await _server.ConnectAsync(_player);

        var reply = await connection.InvokeAsync<HubReply>(
            GameHub.LeaveQueue, new LeaveQueueRequest { Version = ProtocolVersion.Current + 1 });

        Assert.Equal(ErrorCode.UnsupportedVersion, reply.Error?.Code);
        Assert.Empty(_modules.Calls);
    }

    [Fact]
    public async Task Missing_message_is_rejected()
    {
        await using var connection = await _server.ConnectAsync(_player);

        var reply = await connection.InvokeAsync<HubReply>(GameHub.JoinQueue, null);

        Assert.Equal(ErrorCode.InvalidRequest, reply.Error?.Code);
        Assert.Empty(_modules.Calls);
    }

    [Fact]
    public async Task Messages_reach_only_the_addressed_player_in_order()
    {
        await using var connection = await _server.ConnectAsync(_player);
        await using var other = await _server.ConnectAsync(PlayerId.New());
        var received = Record(connection);
        var receivedByOther = Record(other);
        var matches = Enumerable.Range(0, 200).Select(_ => MatchId.New()).ToList();
        var notifier = _server.Services.GetRequiredService<IPlayerNotifier>();

        await notifier.SendAsync(PlayerId.New(), new SearchCancelled());
        foreach (var match in matches) await notifier.SendAsync(_player, new MatchReady(match));

        await Assertions.EventuallyAsync(() => received.Count == matches.Count);
        Assert.Equal(matches, received.Cast<MatchReady>().Select(m => m.Match));
        Assert.Empty(receivedByOther);
    }

    [Fact]
    public async Task Disconnect_is_announced_only_after_the_last_connection_closes()
    {
        var first = await _server.ConnectAsync(_player);
        var second = await _server.ConnectAsync(_player);

        await first.DisposeAsync();
        // The reply proves that the server is still working for this player after the first connection closed.
        await Task.Delay(300);
        Assert.Null((await JoinQueueAsync(second)).Error);
        Assert.DoesNotContain($"disconnected {_player}", _modules.Calls);

        await second.DisposeAsync();
        await Assertions.EventuallyAsync(() => _modules.Calls.Contains($"disconnected {_player}"));
        Assert.Single(_modules.Calls, $"disconnected {_player}");
    }

    [Fact]
    public async Task Disconnect_is_announced_after_a_call_in_progress_ends()
    {
        // Otherwise Matchmaking would first remove the player from the queue and then add them for good.
        var gate = new TaskCompletionSource();
        _modules.JoinQueueGate = gate.Task;
        var connection = await _server.ConnectAsync(_player);
        await connection.SendAsync(GameHub.JoinQueue, new JoinQueueRequest(GameMode.Duel1v1));
        await Task.Delay(200);

        await connection.DisposeAsync();
        await Task.Delay(300);
        gate.SetResult();

        await Assertions.EventuallyAsync(() => _modules.Calls.Count == 2);
        Assert.Equal([$"joinQueue {_player} Duel1v1", $"disconnected {_player}"], _modules.Calls);
    }

    private static Task<HubReply> JoinQueueAsync(HubConnection connection) =>
        connection.InvokeAsync<HubReply>(GameHub.JoinQueue, new JoinQueueRequest(GameMode.Duel1v1));

    private static ConcurrentQueue<ServerMessage> Record(HubConnection connection)
    {
        var received = new ConcurrentQueue<ServerMessage>();
        connection.On<ServerEnvelope>(GameHub.Receive, envelope => received.Enqueue(envelope.Message));
        return received;
    }

    private sealed class DisconnectRecorder(FakeModules modules) : IServerEventHandler<PlayerDisconnected>
    {
        public Task HandleAsync(PlayerDisconnected serverEvent, CancellationToken cancellationToken)
        {
            modules.Calls.Enqueue($"disconnected {serverEvent.Player}");
            return Task.CompletedTask;
        }
    }
}
