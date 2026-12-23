using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Runepawn.Contracts.Match;
using Xunit;
using Xunit.Abstractions;

namespace Runepawn.Server.GameSession.Matches.Tests;

/// <summary>Whole matches on the real server with the real modules. It lives outside the module's own tests for that reason.</summary>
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
        Assert.Equal(MatchEndReason.AllPawnsHome, ended.Reason);
        // The second player may have been away when the match ended.
        if (endings[1] is { } other) Assert.Equal(ended.Places, Assert.IsType<MatchEnded>(other).Places);
        var winner = ended.WinnerSeat == first.Seat ? first : second;
        Assert.Equal(winner.Id.Value, await FindSavedWinnerAsync(ended));

        // Both are free again.
        await Task.WhenAll(first.DisconnectAsync(), second.DisconnectAsync());
        await Task.WhenAll(first.FindMatchAsync(), second.FindMatchAsync());
    }

    [Fact]
    public async Task Bots_finish_a_match_for_players_who_do_nothing()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var running = server.Start(clock);
        await using var gone = await TestPlayer.LogInAsync(running.Address, seed: 1);
        await using var idle = await TestPlayer.LogInAsync(running.Address, seed: 2);
        await Task.WhenAll(gone.FindMatchAsync(), idle.FindMatchAsync());
        await gone.DisconnectAsync();

        var watching = idle.WatchAsync();
        while (!watching.IsCompleted)
        {
            clock.Advance(TimeSpan.FromSeconds(1.5));
            await Task.Delay(1);
        }

        var (ended, messages) = await watching;
        Assert.Equal(MatchEndReason.AllPawnsHome, ended.Reason);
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
