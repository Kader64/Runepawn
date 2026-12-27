using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Xunit;
using Xunit.Abstractions;

namespace Runepawn.Server.GameSession.Matches.Tests;

/// <summary>Whole matches on the real server with the real modules. It lives outside the module's own tests for that reason.</summary>
[Trait("Category", "Long")]
public sealed class FullMatchTests(GameServer server, ITestOutputHelper output) : IClassFixture<GameServer>
{
    [Fact]
    public async Task Two_players_finish_a_match_although_one_keeps_losing_the_connection()
    {
        await using var running = server.Start();
        await using var first = await TestPlayer.LogInAsync(running.Address, seed: 1);
        await using var second = await TestPlayer.LogInAsync(running.Address, seed: 2, disconnectEvery: 25);
        await Task.WhenAll(first.FindMatchAsync(), second.FindMatchAsync());

        var endings = await Task.WhenAll(first.PlayAsync(), second.PlayAsync());

        output.WriteLine($"The second player came back {second.Returns} times.");
        Assert.True(second.Returns >= 2);
        var ended = Assert.IsType<MatchEnded>(endings[0]);
        AssertPlayedToTheEnd(ended);
        // The second player may have been away when the match ended.
        if (endings[1] is { } other) Assert.Equal(ended.Places, Assert.IsType<MatchEnded>(other).Places);
        var winner = ended.WinnerSeat == first.Seat ? first : second;
        Assert.Equal(winner.Id.Value, await FindSavedWinnerAsync(ended));

        // Both are free again.
        await Task.WhenAll(first.DisconnectAsync(), second.DisconnectAsync());
        await Task.WhenAll(first.FindMatchAsync(), second.FindMatchAsync());
    }

    [Fact]
    public async Task Match_ends_when_nobody_returns_from_the_bots()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var running = server.Start(clock);
        await using var first = await TestPlayer.LogInAsync(running.Address, seed: 1);
        await using var second = await TestPlayer.LogInAsync(running.Address, seed: 2);
        await Task.WhenAll(first.FindMatchAsync(), second.FindMatchAsync());

        // Only one of them learns about the end: a player whose time to return has passed gets no more messages.
        var watching = Task.WhenAny(first.WatchAsync(), second.WatchAsync());
        var (ended, messages) = await await HurryAsync(clock, watching, realMilliseconds: 1);
        Assert.Equal(MatchEndReason.PlayersLeft, ended.Reason);
        Assert.Single(messages.OfType<InactivityWarning>());
        Assert.Equal(2, messages.OfType<SeatControlChanged>().Count(change => change.Controller == SeatController.Bot));
    }

    [Fact]
    public async Task Leaving_ends_a_duel_and_blocks_the_next_search_of_the_player_who_left()
    {
        await using var running = server.Start();
        await using var leaving = await TestPlayer.LogInAsync(running.Address, seed: 1);
        await using var staying = await TestPlayer.LogInAsync(running.Address, seed: 2);
        await Task.WhenAll(leaving.FindMatchAsync(), staying.FindMatchAsync());
        var watching = staying.WatchAsync();

        var blockedForMs = await leaving.LeaveAndSearchAgainAsync();

        Assert.True(blockedForMs > 0);
        Assert.Null(await leaving.GetActiveMatchAsync());
        var (ended, _) = await watching;
        Assert.Equal(MatchEndReason.PlayersLeft, ended.Reason);
        Assert.Equal(staying.Id.Value, await FindSavedWinnerAsync(ended));
        await staying.DisconnectAsync();
        await staying.FindOpponentAsync();
    }

    [Fact]
    public async Task Four_players_play_to_the_end_and_the_one_who_leaves_is_last()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var running = server.Start(clock);
        var players = await Task.WhenAll(Enumerable.Range(1, 4)
            .Select(seed => TestPlayer.LogInAsync(running.Address, seed, mode: GameMode.FourPlayers)));
        await Task.WhenAll(players.Select(player => player.FindMatchAsync()));
        var leaving = players[0];
        var playing = players.Skip(1).Select(player => player.PlayAsync()).ToArray();

        await leaving.LeaveAsync();

        var endings = await HurryAsync(clock, Task.WhenAll(playing));
        var places = endings[0]!.Places;
        output.WriteLine($"Places: {string.Join(", ", places)}");
        AssertPlayedToTheEnd(endings[0]!);
        Assert.Equal([0, 1, 2, 3], places.Order());
        Assert.DoesNotContain(places[^1], players.Skip(1).Select(player => player.Seat));
        Assert.All(endings, ended => Assert.Equal(places, ended!.Places));
        Assert.Equal(players.Single(player => player != leaving && player.Seat == places[0]).Id.Value, await FindSavedWinnerAsync(endings[0]!));
        foreach (var player in players) await player.DisposeAsync();
    }

    [Fact]
    public async Task Penalty_for_leaving_four_players_leaves_matches_against_bots_open_and_they_add_nothing()
    {
        // The clock stands still, so the match of the other three and the time left do not change.
        await using var running = server.Start(new FakeTimeProvider(DateTimeOffset.UtcNow));
        var players = await Task.WhenAll(Enumerable.Range(1, 4)
            .Select(seed => TestPlayer.LogInAsync(running.Address, seed, mode: GameMode.FourPlayers)));
        await Task.WhenAll(players.Select(player => player.FindMatchAsync()));
        var leaving = players[0];

        Assert.True(await leaving.LeaveAndSearchAgainAsync() > 0);
        var penalty = await leaving.GetLeavePenaltyAsync();
        Assert.Null(await leaving.PlayAgainstBotAsync());
        await leaving.LeaveAsync();

        Assert.Null(await leaving.GetActiveMatchAsync());
        Assert.Equal(penalty, await leaving.GetLeavePenaltyAsync());
        Assert.NotNull(await players[1].GetActiveMatchAsync());
        foreach (var player in players) await player.DisposeAsync();
    }

    [Fact]
    public async Task Friends_play_with_a_bot_and_leave_without_a_penalty_back_to_their_room()
    {
        await using var running = server.Start(new FakeTimeProvider(DateTimeOffset.UtcNow));
        await using var owner = await TestPlayer.LogInAsync(running.Address, seed: 1);
        await using var friend = await TestPlayer.LogInAsync(running.Address, seed: 2);
        await owner.RoomCallAsync(GameHub.CreateRoom, new CreateRoomRequest());
        await owner.WaitForRoomAsync(_ => true);
        await friend.RoomCallAsync(GameHub.JoinRoom, new JoinRoomRequest(owner.Room!.Code));
        await owner.RoomCallAsync(GameHub.SetRoomBots, new SetRoomBotsRequest(1));
        await friend.RoomCallAsync(GameHub.SetReady, new SetReadyRequest(true));
        await owner.WaitForRoomAsync(room => room.CanStart);

        await owner.RoomCallAsync(GameHub.StartRoom, new StartRoomRequest());
        await Task.WhenAll(owner.WaitForReadyMatchAsync(), friend.WaitForReadyMatchAsync());
        await friend.LeaveAsync();

        Assert.Equal(0, (await friend.GetLeavePenaltyAsync()).BlockedForMs);
        await friend.WaitForRoomAsync(room => room.Members.Select(member => member.State).SequenceEqual([RoomMemberState.Playing, RoomMemberState.NotReady]));
        // The only one who stayed takes the win.
        await owner.LeaveAsync();
        await owner.WaitForRoomAsync(room => room.Members.All(member => member.State != RoomMemberState.Playing));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Player_finishes_a_match_against_bots(int bots)
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var running = server.Start(clock);
        await using var player = await TestPlayer.LogInAsync(running.Address, seed: 1, mode: GameMode.BotMatch, bots: bots);
        await player.FindMatchAsync();

        var ended = await HurryAsync(clock, player.PlayAsync());

        AssertPlayedToTheEnd(ended!);
        Assert.Equal(Enumerable.Range(0, bots + 1), ended!.Places.Order());
    }

    /// <summary>The rolls are random, so either the pawns come home or the turns run out first.</summary>
    private static void AssertPlayedToTheEnd(MatchEnded ended) =>
        Assert.True(ended.Reason is MatchEndReason.AllPawnsHome or MatchEndReason.RoundLimit, $"The match ended by {ended.Reason}.");

    /// <summary>Bots take 1.5 s for every decision, so the clock runs much faster than the real one until the match ends.</summary>
    /// <param name="realMilliseconds">How long each 1.5 s lasts. The default leaves the players time to act.</param>
    private static async Task<T> HurryAsync<T>(FakeTimeProvider clock, Task<T> match, int realMilliseconds = 10)
    {
        while (!match.IsCompleted)
        {
            clock.Advance(TimeSpan.FromSeconds(1.5));
            await Task.Delay(realMilliseconds);
        }
        return await match;
    }

    /// <summary>The result is saved just after the players learn about it.</summary>
    private async Task<Guid?> FindSavedWinnerAsync(MatchEnded ended)
    {
        await using var source = NpgsqlDataSource.Create(server.ConnectionString);
        for (var i = 0; i < 100; i++)
        {
            await using var command = source.CreateCommand("SELECT winner FROM game_session.matches WHERE match_id = $1");
            command.Parameters.Add(new() { Value = ended.Match.Value });
            if (await command.ExecuteScalarAsync() is Guid winner) return winner;
            await Task.Delay(50);
        }
        return null;
    }
}
