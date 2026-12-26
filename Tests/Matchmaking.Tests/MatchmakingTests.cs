using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Matchmaking.Tests;

public sealed class MatchmakingTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private TestModule _module = null!;
    private readonly PlayerId _anna = PlayerId.New();
    private readonly PlayerId _bartek = PlayerId.New();
    private readonly PlayerId _celina = PlayerId.New();
    private readonly PlayerId _darek = PlayerId.New();

    public async Task InitializeAsync() => _module = await TestModule.StartAsync(database.ConnectionString);

    public async Task DisposeAsync() => await _module.DisposeAsync();

    [Fact]
    public async Task Players_are_paired_in_the_order_they_joined()
    {
        foreach (var player in new[] { _anna, _bartek, _celina, _darek }) Assert.Null(await _module.JoinAsync(player));

        var matches = _module.Matches.ToArray();
        Assert.Equal(2, matches.Length);
        Assert.Equal([_anna, _bartek], matches[0].Players);
        Assert.Equal([_celina, _darek], matches[1].Players);
        Assert.NotEqual(matches[0].Match, matches[1].Match);
    }

    [Fact]
    public async Task A_lonely_player_keeps_waiting()
    {
        Assert.Null(await _module.JoinAsync(_anna));

        Assert.Empty(_module.Matches);
        Assert.Equal([new SearchStarted(GameMode.Duel1v1)], _module.SentTo(_anna));
    }

    [Fact]
    public async Task Search_starts_for_both_players_before_the_match_is_announced()
    {
        ServerMessage[] sentBefore = [];
        _module.OnMatchFound = _ =>
        {
            sentBefore = [.. _module.Sent.Select(s => s.Message)];
            return Task.CompletedTask;
        };

        await PairAsync(_anna, _bartek);

        Assert.Equal([new SearchStarted(GameMode.Duel1v1), new SearchStarted(GameMode.Duel1v1)], sentBefore);
    }

    [Fact]
    public async Task Player_cannot_join_the_queue_twice()
    {
        await _module.JoinAsync(_anna);

        Assert.Equal(ErrorCode.AlreadyInQueue, await _module.JoinAsync(_anna));
        Assert.Empty(_module.Matches);
        Assert.Single(_module.SentTo(_anna));
    }

    [Fact]
    public async Task Player_cannot_join_from_a_second_device_while_the_loadout_is_checked()
    {
        var gate = new TaskCompletionSource();
        var ready = _module.OnLoadoutCheck;
        _module.OnLoadoutCheck = async player =>
        {
            await gate.Task;
            return await ready(player);
        };
        var first = _module.JoinAsync(_anna);

        Assert.Equal(ErrorCode.AlreadyInQueue, await _module.JoinAsync(_anna));

        gate.SetResult();
        Assert.Null(await first);
        Assert.Empty(_module.Matches);
    }

    [Fact]
    public async Task Paired_player_cannot_search_until_the_match_ends()
    {
        var match = await PairAsync(_anna, _bartek);
        await _module.JoinAsync(_celina);

        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_bartek));
        Assert.Single(_module.Matches);

        await _module.PublishAsync(Completed(match));

        Assert.Null(await _module.JoinAsync(_anna));
        Assert.Equal([_celina, _anna], _module.Matches.Last().Players);
    }

    [Fact]
    public async Task Repeated_end_of_an_old_match_does_not_release_the_player_from_the_new_one()
    {
        var old = await PairAsync(_anna, _bartek);
        await _module.PublishAsync(Completed(old));
        await PairAsync(_anna, _bartek);

        await _module.PublishAsync(Completed(old));

        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Cancelling_removes_the_player_from_the_queue()
    {
        await _module.JoinAsync(_anna);

        Assert.Null(await _module.LeaveAsync(_anna));
        await PairAsync(_bartek, _celina);

        Assert.Equal([_bartek, _celina], Assert.Single(_module.Matches).Players);
        Assert.IsType<SearchCancelled>(_module.SentTo(_anna).Last());
        Assert.Null(await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Only_a_waiting_player_can_cancel()
    {
        Assert.Equal(ErrorCode.NotInQueue, await _module.LeaveAsync(_anna));

        await PairAsync(_anna, _bartek);

        Assert.Equal(ErrorCode.NotInQueue, await _module.LeaveAsync(_anna));
        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
        Assert.DoesNotContain(_module.Sent, s => s.Message is SearchCancelled);
    }

    [Fact]
    public async Task Disconnecting_removes_the_player_from_the_queue()
    {
        await _module.JoinAsync(_anna);

        await _module.PublishAsync(new PlayerDisconnected(_anna));
        await PairAsync(_bartek, _celina);

        Assert.Equal([_bartek, _celina], Assert.Single(_module.Matches).Players);
        Assert.IsType<SearchFailed>(_module.SentTo(_anna).Last());
        Assert.Null(await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Disconnecting_does_not_end_a_match()
    {
        await PairAsync(_anna, _bartek);

        await _module.PublishAsync(new PlayerDisconnected(_anna));

        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
        Assert.DoesNotContain(_module.Sent, s => s.Message is SearchFailed);
    }

    [Fact]
    public async Task Late_disconnection_does_not_break_a_new_join_in_progress()
    {
        // The player is already back on a new connection when the event about the old one is handled.
        var ready = _module.OnLoadoutCheck;
        _module.OnLoadoutCheck = async player =>
        {
            await _module.PublishAsync(new PlayerDisconnected(player));
            return await ready(player);
        };

        await PairAsync(_anna, _bartek);

        Assert.Single(_module.Matches);
        Assert.DoesNotContain(_module.Sent, s => s.Message is SearchFailed);
    }

    [Fact]
    public async Task Failed_match_is_reported_and_both_players_can_search_again()
    {
        var error = new Error(ErrorCode.MatchCreationFailed);
        // As in GameSession, the failure is published while MatchFound is still being handled.
        _module.OnMatchFound = found => _module.PublishAsync(new MatchCreationFailed(found.Match, found.Players, error));

        await PairAsync(_anna, _bartek);

        Assert.Equal(new SearchFailed(error), _module.SentTo(_anna).Last());
        Assert.Equal(new SearchFailed(error), _module.SentTo(_bartek).Last());

        _module.OnMatchFound = _ => Task.CompletedTask;
        await PairAsync(_anna, _bartek);
        Assert.Equal(2, _module.Matches.Count);
    }

    [Fact]
    public async Task Player_without_a_ready_loadout_is_rejected()
    {
        var ready = _module.OnLoadoutCheck;
        _module.OnLoadoutCheck = _ => Task.FromResult(Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete));

        Assert.Equal(ErrorCode.LoadoutIncomplete, await _module.JoinAsync(_anna));
        Assert.Empty(_module.Sent);

        _module.OnLoadoutCheck = ready;
        Assert.Null(await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Crash_of_the_loadout_check_does_not_block_the_player()
    {
        var ready = _module.OnLoadoutCheck;
        _module.OnLoadoutCheck = _ => throw new TimeoutException();
        await Assert.ThrowsAsync<TimeoutException>(() => _module.JoinAsync(_anna));

        _module.OnLoadoutCheck = ready;
        Assert.Null(await _module.JoinAsync(_anna));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Bot_match_is_found_at_once(int bots)
    {
        await _module.JoinAsync(_bartek);

        Assert.Null(await _module.JoinAsync(_anna, GameMode.BotMatch, bots));

        var match = Assert.Single(_module.Matches);
        Assert.Equal((GameMode.BotMatch, bots), (match.Mode, match.Bots));
        Assert.Equal([_anna], match.Players);
        Assert.Equal([new SearchStarted(GameMode.BotMatch)], _module.SentTo(_anna));
        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Four_players_are_gathered_apart_from_the_duels()
    {
        foreach (var player in new[] { _anna, _bartek, _celina })
        {
            Assert.Null(await _module.JoinAsync(player, GameMode.FourPlayers));
            Assert.Null(await _module.JoinAsync(PlayerId.New()));
        }
        Assert.DoesNotContain(_module.Matches, found => found.Mode == GameMode.FourPlayers);

        Assert.Null(await _module.JoinAsync(_darek, GameMode.FourPlayers));

        var match = Assert.Single(_module.Matches, found => found.Mode == GameMode.FourPlayers);
        Assert.Equal([_anna, _bartek, _celina, _darek], match.Players);
        Assert.Equal(0, match.Bots);
    }

    [Fact]
    public async Task Everyone_waiting_for_four_players_sees_who_is_there()
    {
        await _module.JoinAsync(_anna, GameMode.FourPlayers);
        AssertProgress(_anna, _anna);
        await _module.JoinAsync(_bartek, GameMode.FourPlayers);
        await _module.JoinAsync(_celina, GameMode.FourPlayers);
        AssertProgress(_anna, _anna, _bartek, _celina);
        AssertProgress(_celina, _anna, _bartek, _celina);

        await _module.LeaveAsync(_anna);
        AssertProgress(_bartek, _bartek, _celina);
        Assert.IsType<SearchCancelled>(_module.SentTo(_anna).Last());

        await _module.PublishAsync(new PlayerDisconnected(_celina));
        AssertProgress(_bartek, _bartek);
        Assert.Empty(_module.Matches);
    }

    [Fact]
    public async Task Two_of_four_can_agree_to_start_a_duel_after_ten_seconds()
    {
        await _module.JoinAsync(_anna, GameMode.FourPlayers);
        await _module.JoinAsync(_bartek, GameMode.FourPlayers);
        Assert.Equal((null, 30_000), Offer(_anna));
        Assert.Equal(ErrorCode.InvalidRequest, await _module.StartNowAsync(_anna));
        Assert.Equal(ErrorCode.NotInQueue, await _module.StartNowAsync(_celina));

        _module.Clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(("", 20_000), Offer(_bartek));

        Assert.Null(await _module.StartNowAsync(_anna));
        Assert.Null(await _module.StartNowAsync(_anna));
        Assert.Equal(($"{_anna}", 20_000), Offer(_bartek));
        Assert.Empty(_module.Matches);

        Assert.Null(await _module.StartNowAsync(_bartek));
        var match = await _module.WaitForMatchAsync();
        Assert.Equal([_anna, _bartek], match.Players);
        Assert.Equal((GameMode.Duel1v1, 0), (match.Mode, match.Bots));
        Assert.Equal(ErrorCode.AlreadyInMatch, await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task New_player_must_agree_too_and_the_one_who_does_not_may_leave()
    {
        foreach (var player in new[] { _anna, _bartek, _celina }) await _module.JoinAsync(player, GameMode.FourPlayers);
        _module.Clock.Advance(TimeSpan.FromSeconds(12));
        await _module.StartNowAsync(_anna);
        await _module.LeaveAsync(_bartek);
        await _module.StartNowAsync(_celina);

        var match = await _module.WaitForMatchAsync();
        Assert.Equal([_anna, _celina], match.Players);
        await _module.PublishAsync(Completed(match));
        _module.Matches.Clear();

        await _module.JoinAsync(_anna, GameMode.FourPlayers);
        await _module.JoinAsync(_bartek, GameMode.FourPlayers);
        _module.Clock.Advance(TimeSpan.FromSeconds(12));
        await _module.StartNowAsync(_anna);
        await _module.JoinAsync(_celina, GameMode.FourPlayers);
        await _module.StartNowAsync(_celina);
        Assert.Empty(_module.Matches);
        // The only one who has not agreed.
        await _module.LeaveAsync(_bartek);
        Assert.Equal([_anna, _celina], (await _module.WaitForMatchAsync()).Players);
    }

    [Fact]
    public async Task Three_who_agree_play_without_bots()
    {
        foreach (var player in new[] { _anna, _bartek, _celina }) await _module.JoinAsync(player, GameMode.FourPlayers);
        _module.Clock.Advance(TimeSpan.FromSeconds(10));
        foreach (var player in new[] { _anna, _bartek, _celina }) await _module.StartNowAsync(player);

        var match = await _module.WaitForMatchAsync();
        Assert.Equal((GameMode.FourPlayers, 3, 0), (match.Mode, match.Players.Count, match.Bots));
    }

    [Theory]
    [InlineData(1, GameMode.BotMatch)]
    [InlineData(2, GameMode.FourPlayers)]
    [InlineData(3, GameMode.FourPlayers)]
    public async Task Bots_take_the_free_places_after_thirty_seconds(int waiting, GameMode mode)
    {
        PlayerId[] players = [.. new[] { _anna, _bartek, _celina }.Take(waiting)];
        foreach (var player in players)
        {
            await _module.JoinAsync(player, GameMode.FourPlayers);
            // The one who waits the longest decides.
            _module.Clock.Advance(TimeSpan.FromSeconds(9));
        }
        _module.Clock.Advance(TimeSpan.FromSeconds(29 - waiting * 9));
        await Task.Delay(50);
        Assert.Empty(_module.Matches);
        _module.Clock.Advance(TimeSpan.FromSeconds(1));

        var match = await _module.WaitForMatchAsync();
        Assert.Equal(players, match.Players);
        Assert.Equal((mode, 4 - waiting), (match.Mode, match.Bots));
    }

    [Fact]
    public async Task Duel_waits_for_a_player_without_end()
    {
        await _module.JoinAsync(_anna);
        _module.Clock.Advance(TimeSpan.FromMinutes(5));
        await Task.Delay(50);

        Assert.Empty(_module.Matches);
        Assert.Equal(ErrorCode.InvalidRequest, await _module.StartNowAsync(_anna));
    }

    [Theory]
    [InlineData(GameMode.Friends, 0)]
    [InlineData(GameMode.BotMatch, 0)]
    [InlineData(GameMode.BotMatch, JoinQueueRequest.MaxBots + 1)]
    [InlineData(GameMode.Duel1v1, 1)]
    [InlineData(GameMode.FourPlayers, 1)]
    [InlineData((GameMode)99, 0)]
    public async Task Wrong_mode_or_number_of_bots_is_rejected(GameMode mode, int bots)
    {
        Assert.Equal(ErrorCode.InvalidRequest, await _module.JoinAsync(_anna, mode, bots));
        Assert.Equal(ErrorCode.NotInQueue, await _module.LeaveAsync(_anna));
    }

    [Fact]
    public async Task Many_players_joining_and_cancelling_at_once_never_share_a_match()
    {
        var players = Enumerable.Range(0, 1001).Select(_ => PlayerId.New()).ToArray();

        await Parallel.ForEachAsync(players, new ParallelOptions { MaxDegreeOfParallelism = 16 }, async (player, _) =>
        {
            // Each player also tries to join from a second device.
            await Task.WhenAll(Task.Run(() => _module.JoinAsync(player)), Task.Run(() => _module.JoinAsync(player)));
            if (await _module.LeaveAsync(player) is null) await _module.JoinAsync(player);
        });

        var paired = _module.Matches.SelectMany(m => m.Players).ToArray();
        Assert.All(_module.Matches, m => Assert.Equal(2, m.Players.Count));
        Assert.Equal(1000, paired.Length);
        Assert.Equal(1000, paired.Distinct().Count());
    }

    private async Task<MatchFound> PairAsync(PlayerId first, PlayerId second)
    {
        Assert.Null(await _module.JoinAsync(first));
        Assert.Null(await _module.JoinAsync(second));
        return _module.Matches.Last();
    }

    /// <summary>Who agreed to start now, or <c>null</c> when it is not offered, and the time until bots join.</summary>
    private (string? Ready, int? BotsJoinInMs) Offer(PlayerId player)
    {
        var progress = Assert.IsType<SearchProgress>(_module.SentTo(player).Last());
        return (progress.ReadyToStart is { } ready ? string.Join(' ', ready) : null, progress.BotsJoinInMs);
    }

    private void AssertProgress(PlayerId receiver, params PlayerId[] waiting)
    {
        var progress = Assert.IsType<SearchProgress>(_module.SentTo(receiver).Last());
        Assert.Equal(4, progress.PlayersNeeded);
        Assert.Equal(waiting.Select(TestModule.Summary), progress.Players);
    }

    private static MatchCompleted Completed(MatchFound match) =>
        new(match.Match, match.Players, match.Players[0], MatchEndReason.AllPawnsHome, DateTimeOffset.UtcNow, [.. match.Players], [],
            match.Mode, DateTimeOffset.UtcNow, 1, []);
}
