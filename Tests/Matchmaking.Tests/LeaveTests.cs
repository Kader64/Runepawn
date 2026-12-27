using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Matchmaking.Tests;

/// <summary>Players who leave matches must wait before they can search again. No test depends on the real numbers.</summary>
public sealed class LeaveTests(Database database) : IClassFixture<Database>
{
    private readonly PlayerId _anna = PlayerId.New();

    [Fact]
    public async Task Player_who_left_a_match_waits_as_long_as_announced()
    {
        await using var module = await TestModule.StartAsync(database.ConnectionString);
        var announced = (await module.GetPenaltyAsync(_anna)).NextBlockMs;
        Assert.True(announced > 0);

        await PlayAndLeaveAsync(module);

        var refused = (await module.TryJoinAsync(_anna)).Error!;
        Assert.Equal((ErrorCode.SearchBlocked, announced), (refused.Code, refused.RetryAfterMs));
        Assert.Equal(announced, (await module.GetPenaltyAsync(_anna)).BlockedForMs);

        module.Clock.Advance(TimeSpan.FromMilliseconds(announced - 1));
        Assert.Equal(1, (await module.TryJoinAsync(_anna)).Error?.RetryAfterMs);
        module.Clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Null(await module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Every_next_leave_costs_more_and_a_restart_does_not_help()
    {
        var last = 0;
        for (var i = 0; i < 3; i++)
        {
            await using var module = await TestModule.StartAsync(database.ConnectionString);
            await PlayAndLeaveAsync(module);

            await using var restarted = await TestModule.StartAsync(database.ConnectionString);
            var blocked = (await restarted.GetPenaltyAsync(_anna)).BlockedForMs;
            Assert.True(blocked > last);
            last = blocked;
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task Leaving_after_finishing_or_against_bots_costs_nothing(bool hasFinished, bool againstPlayers)
    {
        await using var module = await TestModule.StartAsync(database.ConnectionString);

        await PlayAndLeaveAsync(module, hasFinished, againstPlayers);

        // The match still goes on for the others.
        Assert.Null(await module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Player_with_a_penalty_can_still_play_against_bots()
    {
        await using var module = await TestModule.StartAsync(database.ConnectionString);
        await PlayAndLeaveAsync(module);

        Assert.Equal(ErrorCode.SearchBlocked, await module.JoinAsync(_anna, GameMode.FourPlayers));
        Assert.Null(await module.JoinAsync(_anna, GameMode.BotMatch, bots: 1));
    }

    [Fact]
    public async Task Only_the_player_who_left_is_released()
    {
        await using var module = await TestModule.StartAsync(database.ConnectionString);
        var opponent = await PlayAndLeaveAsync(module);

        Assert.Equal(ErrorCode.AlreadyInMatch, await module.JoinAsync(opponent));
        Assert.Equal(0, (await module.GetPenaltyAsync(opponent)).BlockedForMs);
    }

    [Fact]
    public void Penalty_grows_to_the_last_number_and_falls_when_old_leaves_expire()
    {
        var penalty = LeavePenalty.Parse("""{"windowHours":24,"blockMinutes":[2,10,30]}""");
        var start = DateTimeOffset.UnixEpoch;
        DateTimeOffset[] leaves = [start, start.AddHours(1), start.AddHours(2), start.AddHours(3)];

        Assert.Equal([2, 10, 30, 30], leaves.Select((leave, i) => penalty.TimeLeft(leaves[..(i + 1)], leave).TotalMinutes));
        Assert.Equal(TimeSpan.FromMinutes(5), penalty.TimeLeft(leaves, start.AddHours(3).AddMinutes(25)));
        Assert.Equal(TimeSpan.Zero, penalty.TimeLeft(leaves, start.AddHours(4)));
        Assert.Equal(TimeSpan.FromMinutes(10), penalty.Next(leaves, start.AddHours(26)));
        Assert.Equal(TimeSpan.FromMinutes(2), penalty.Next(leaves, start.AddHours(27)));
        Assert.Equal(TimeSpan.Zero, penalty.TimeLeft([], start));
    }

    [Theory]
    [InlineData("""{"windowHours":0,"blockMinutes":[2]}""")]
    [InlineData("""{"windowHours":24,"blockMinutes":[]}""")]
    [InlineData("""{"windowHours":24,"blockMinutes":[2,-1]}""")]
    public void Wrong_numbers_are_refused(string json) => Assert.Throws<InvalidDataException>(() => LeavePenalty.Parse(json));

    /// <returns>The opponent, who is still in the match.</returns>
    private async Task<PlayerId> PlayAndLeaveAsync(TestModule module, bool hasFinished = false, bool againstPlayers = true)
    {
        // Earlier penalties are over.
        module.Clock.Advance(TimeSpan.FromMilliseconds((await module.GetPenaltyAsync(_anna)).BlockedForMs));
        var opponent = PlayerId.New();
        Assert.Null(await module.JoinAsync(_anna));
        Assert.Null(await module.JoinAsync(opponent));
        await module.PublishAsync(
            new PlayerLeftMatch(module.Matches.Last().Match, _anna, hasFinished, againstPlayers, module.Clock.GetUtcNow()));
        return opponent;
    }
}
