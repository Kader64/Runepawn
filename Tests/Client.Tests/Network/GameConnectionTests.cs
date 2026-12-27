using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Xunit;

namespace Runepawn.Client.Tests.Network;

public sealed class GameConnectionTests
{
    private static readonly MatchId Match = MatchId.New();

    [Fact]
    public async Task Search_connects_and_passes_messages_on_under_their_own_type()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        Assert.True((await network.Matchmaking.JoinQueueAsync(GameMode.Duel1v1)).IsSuccess);
        await network.Bus.WaitForAsync<SearchStarted>();
        await network.Server.SendAsync(new MatchReady(Match));
        await network.Bus.WaitForAsync<MatchReady>();

        Assert.Equal(
        [
            new ConnectionStateChanged(ConnectionState.Connecting),
            new ConnectionStateChanged(ConnectionState.Connected),
            new SearchStarted(GameMode.Duel1v1),
            new MatchReady(Match),
        ], network.Bus.Events);
    }

    [Fact]
    public async Task Break_is_noticed_also_before_the_first_search()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        await network.Server.StopAsync();
        await network.Bus.WaitForStateAsync(ConnectionState.Reconnecting);
        await network.Server.StartAsync();
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
    }

    [Fact]
    public async Task Server_refusal_is_returned()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        network.Server.HubError = ErrorCode.LoadoutIncomplete;

        Assert.Equal(ErrorCode.LoadoutIncomplete, (await network.Matchmaking.JoinQueueAsync(default)).Error?.Code);
    }

    [Fact]
    public async Task Match_calls_reach_the_server()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        Assert.True((await network.Match.JoinMatchAsync(Match)).IsSuccess);
        Assert.True((await network.Match.SubmitActionAsync(Match, 7, new RollDice())).IsSuccess);
        Assert.True((await network.Match.ConfirmPresenceAsync(Match)).IsSuccess);

        Assert.Contains("submitAction 7 RollDice", network.Server.Calls);
        Assert.Contains("confirmPresence", network.Server.Calls);
        await network.Bus.WaitForAsync<MatchSnapshot>();
    }

    [Fact]
    public async Task Calls_about_a_room_reach_the_server_in_order()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        var player = PlayerId.New();

        Task<Result>[] calls =
        [
            network.Rooms.CreateRoomAsync(), network.Rooms.JoinRoomAsync("K7MWQ4"), network.Rooms.SetReadyAsync(true), network.Rooms.SetBotsAsync(2),
            network.Rooms.RemovePlayerAsync(player), network.Rooms.StartRoomAsync(), network.Rooms.LeaveRoomAsync(), network.Matchmaking.StartNowAsync(),
        ];
        Assert.All(await Task.WhenAll(calls), result => Assert.True(result.IsSuccess));

        Assert.Equal(["createRoom", "joinRoom K7MWQ4", "setReady True", "setRoomBots 2", $"removeFromRoom {player}", "startRoom", "leaveRoom", "startNow"],
            network.Server.Calls.Where(call => call.Contains("oom") || call.StartsWith("setReady") || call == "startNow"));

        network.Server.HubError = ErrorCode.RoomFull;
        Assert.Equal(ErrorCode.RoomFull, (await network.Rooms.JoinRoomAsync("K7MWQ4")).Error?.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(ErrorCode.MatchAlreadyEnded)]
    public async Task Does_not_return_to_a_match_the_player_left(ErrorCode? answer)
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        network.Server.HubError = answer;

        Assert.Equal(answer, (await network.Match.LeaveMatchAsync(Match)).Error?.Code);
        network.Server.DropConnections();
        await network.Bus.WaitForStateAsync(ConnectionState.Reconnecting);
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);

        Assert.Contains($"leaveMatch {Match}", network.Server.Calls);
        Assert.Equal(1, network.Server.CountCalls($"joinMatch {Match}"));
    }

    [Fact]
    public async Task Leave_penalty_comes_from_the_server()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        Assert.Equal(new LeavePenaltyResponse(90_000, 600_000), (await network.Matchmaking.GetLeavePenaltyAsync()).Value);
    }

    [Fact]
    public async Task Returns_to_the_match_and_fetches_the_state_after_losing_the_network()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        await network.Bus.WaitForAsync<MatchSnapshot>();

        await network.Server.StopAsync();
        await network.Bus.WaitForStateAsync(ConnectionState.Reconnecting);
        // Long enough for several failed attempts.
        await Task.Delay(500);
        Assert.Equal(ErrorCode.NoConnection, (await network.Match.SubmitActionAsync(Match, 1, new RollDice())).Error?.Code);
        // The access token expired in the meantime.
        network.Server.AccessToken = "changed";
        await network.Server.StartAsync();

        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        await network.Bus.WaitForAsync<MatchSnapshot>(2);
        Assert.Equal(
            [ConnectionState.Connecting, ConnectionState.Connected, ConnectionState.Reconnecting, ConnectionState.Connected],
            network.Bus.States);
        Assert.Equal(1, network.Server.CountCalls("refresh"));
        // The lost action was not repeated, because the new state may ask for a different decision.
        Assert.DoesNotContain(network.Server.Calls, call => call.StartsWith("submitAction"));
        Assert.True((await network.Match.SubmitActionAsync(Match, 1, new RollDice())).IsSuccess);
    }

    [Fact]
    public async Task Survives_repeated_breaks()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        // The reply can overtake the snapshot, and a break drops messages that are still waiting.
        await network.Bus.WaitForAsync<MatchSnapshot>();

        for (var round = 2; round < 7; round++)
        {
            network.Server.DropConnections();
            await network.Bus.WaitForAsync<MatchSnapshot>(round);
            await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        }
    }

    [Fact]
    public async Task Missing_reply_means_a_lost_connection()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        var gate = new TaskCompletionSource();
        network.Server.HubGate = gate.Task;

        var submit = network.Match.SubmitActionAsync(Match, 1, new RollDice());
        await Eventually.TrueAsync(() => network.Server.Calls.Contains("submitAction 1 RollDice"), "the call");
        network.Server.HubGate = Task.CompletedTask;

        Assert.Equal(ErrorCode.NoConnection, (await submit).Error?.Code);
        await network.Bus.WaitForAsync<MatchSnapshot>(2);
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        gate.SetResult();
    }

    [Fact]
    public async Task Silent_server_means_a_lost_connection()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Server.StopAsync();
        network.Server.PingInterval = TimeSpan.FromMinutes(1);
        await network.Server.StartAsync();
        await network.Match.JoinMatchAsync(Match);

        // No call is in progress, like while waiting for the opponent.
        await network.Bus.WaitForStateAsync(ConnectionState.Reconnecting);
        await network.Bus.WaitForAsync<MatchSnapshot>(2);
    }

    [Fact]
    public async Task Joining_a_match_while_offline_succeeds_later()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Server.StopAsync();

        Assert.Equal(ErrorCode.NoConnection, (await network.Match.JoinMatchAsync(Match)).Error?.Code);
        await network.Server.StartAsync();

        await network.Bus.WaitForAsync<MatchSnapshot>();
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
    }

    [Fact]
    public async Task Finished_match_is_not_joined_again()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        await network.Server.SendAsync(new MatchEnded(Match, [0, 1], MatchEndReason.AllPawnsHome));
        await network.Bus.WaitForAsync<MatchEnded>();

        network.Server.DropConnections();
        await Eventually.TrueAsync(() => network.Server.CountCalls("connect") == 2, "reconnection");
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);

        Assert.Equal(1, network.Server.CountCalls($"joinMatch {Match}"));
    }

    [Fact]
    public async Task Match_that_ended_while_offline_does_not_block_the_connection()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        network.Server.JoinMatchError = ErrorCode.MatchAlreadyEnded;

        network.Server.DropConnections();
        await network.Bus.WaitForStateAsync(ConnectionState.Reconnecting);
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        Assert.Equal(2, network.Server.CountCalls($"joinMatch {Match}"));

        network.Server.DropConnections();
        await Eventually.TrueAsync(() => network.Server.CountCalls("connect") == 3, "reconnection");
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        Assert.Equal(2, network.Server.CountCalls($"joinMatch {Match}"));
    }

    [Fact]
    public async Task Break_during_a_search_stops_it_and_tells_the_player()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Matchmaking.JoinQueueAsync(default);
        await network.Bus.WaitForAsync<SearchStarted>();

        network.Server.DropConnections();
        await network.Bus.WaitForAsync<SearchFailed>();
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);

        Assert.Equal(new SearchFailed(new Error(ErrorCode.NoConnection)), Assert.Single(network.Bus.Events.OfType<SearchFailed>()));
        // The server may not have noticed the break, so the player is taken out of the queue.
        Assert.Equal(1, network.Server.CountCalls("leaveQueue"));
        Assert.DoesNotContain(network.Bus.Events, e => e is MatchReady);
    }

    [Fact]
    public async Task Match_found_during_the_break_is_announced_once()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Matchmaking.JoinQueueAsync(default);
        await network.Bus.WaitForAsync<SearchStarted>();
        network.Server.ActiveMatch = Match;

        network.Server.DropConnections();
        await network.Bus.WaitForAsync<MatchReady>();
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        await network.Server.SendAsync(new MatchReady(Match));
        await network.Server.SendAsync(new SearchCancelled());
        await network.Bus.WaitForAsync<SearchCancelled>();

        Assert.Equal(new MatchReady(Match), Assert.Single(network.Bus.Events.OfType<MatchReady>()));
    }

    [Fact]
    public async Task Cancelled_search_does_not_fail_later()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        // Not awaited: the player cancels before the search has begun.
        var join = network.Matchmaking.JoinQueueAsync(default);
        await Eventually.TrueAsync(() => network.Server.Calls.Contains("connect"), "connection");
        Assert.True((await network.Matchmaking.LeaveQueueAsync()).IsSuccess);
        Assert.True((await join).IsSuccess);
        Assert.Equal(["joinQueue", "leaveQueue"], network.Server.Calls.Where(c => c.EndsWith("Queue")));
        await network.Bus.WaitForAsync<SearchCancelled>();

        network.Server.DropConnections();
        await Eventually.TrueAsync(() => network.Server.CountCalls("connect") == 2, "reconnection");
        await network.Bus.WaitForStateAsync(ConnectionState.Connected);
        Assert.DoesNotContain(network.Bus.Events, e => e is SearchFailed);
    }

    [Fact]
    public async Task Session_that_expired_during_a_match_stops_reconnecting()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Match.JoinMatchAsync(Match);
        (network.Server.AccessToken, network.Server.RefreshToken) = ("changed", "changed");
        network.Server.LoginError = ErrorCode.InvalidDeviceCredentials;

        network.Server.DropConnections();
        await network.Bus.WaitForAsync<SessionExpired>();
        await network.Bus.WaitForStateAsync(ConnectionState.Disconnected);
        var logins = network.Server.CountCalls("login");
        await Task.Delay(300);

        Assert.Equal(logins, network.Server.CountCalls("login"));
        Assert.Equal(ConnectionState.Disconnected, network.Bus.States[^1]);
    }
}
