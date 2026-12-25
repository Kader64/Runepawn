using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>Turn time, inactivity, the bot and coming back.</summary>
public sealed class TimeTests(Database database) : IClassFixture<Database>
{
    private static readonly MovePawn MoveA = new(new PawnRef(0, 0));

    [Fact]
    public async Task Server_finishes_the_turn_with_the_most_advanced_pawn_when_the_time_runs_out()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        // Pawn 1 is ahead of pawn 0.
        await match.ActAsync(match.A, new RollDice(), new MovePawn(new PawnRef(0, 1)), new EndTurn());
        await match.PlayTurnAsync(match.B);
        var known = match.EventsOf(match.B).Count;

        match.Pass(9.9);
        Assert.Equal(known, match.EventsOf(match.B).Count);
        match.Pass(0.1);

        Assert.Equal(
            [typeof(DiceRolled), typeof(PawnMoved), typeof(TurnEnded), typeof(TurnStarted)],
            match.EventsOf(match.B).Skip(known).Select(e => e.GetType()));
        Assert.Equal(new PawnRef(0, 1), match.EventsOf(match.B).OfType<PawnMoved>().Last().Pawn);
        Assert.Equal(10_000, match.SentTo<MatchUpdate>(match.B)[^1].TurnTimeLeftMs);
        Assert.NotNull(match.PromptOf(match.B));
        Assert.Null(match.PromptOf(match.A));
    }

    [Fact]
    public async Task Answer_after_the_time_is_stale()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        match.Pass(14);

        Assert.Equal(ErrorCode.StaleAction, await match.SubmitAsync(match.A, 1, new RollDice()));
    }

    [Fact]
    public async Task Every_action_resets_the_time()
    {
        await using var module = await StartModuleAsync();
        module.Dice.Enqueue(6);
        var match = await TestMatch.StartAsync(module);
        foreach (var action in new GameAction[] { new RollDice(), MoveA, new RollDice(), MoveA, FakeRules.Secret })
        {
            match.Pass(9.9);
            await match.ActAsync(match.A, action);
            Assert.Equal(10_000, match.SentTo<MatchUpdate>(match.A)[^1].TurnTimeLeftMs);
        }

        match.Pass(10);
        Assert.NotNull(match.PromptOf(match.B));
    }

    [Fact]
    public async Task Player_gets_the_extra_roll_that_the_server_rolled_for_them()
    {
        await using var module = await StartModuleAsync();
        module.Dice.Enqueue(6);
        var match = await TestMatch.StartAsync(module);

        match.Pass(14);

        Assert.IsType<ExtraRollGranted>(match.EventsOf(match.A)[^1]);
        Assert.Equal(2, match.PromptOf(match.A)!.ActionNumber);
        Assert.Empty(match.SentTo<InactivityWarning>(match.A));
    }

    [Fact]
    public async Task Warning_comes_only_after_a_turn_without_any_action()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        await match.ActAsync(match.A, new RollDice());
        match.Pass(10);
        Assert.Empty(match.SentTo<InactivityWarning>(match.A));

        match.Pass(10);

        Assert.Equal([new InactivityWarning(match.Id, 30_000)], match.SentTo<InactivityWarning>(match.B));
        Assert.Empty(match.SentTo<InactivityWarning>(match.A));
    }

    [Fact]
    public async Task Bot_takes_over_after_the_warning_and_plays_at_a_pace_the_opponent_can_follow()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        match.Pass(14);
        match.Pass(9);
        await match.PlayTurnAsync(match.B);
        match.Pass(10);
        match.Pass(1);
        await match.PlayTurnAsync(match.B);
        match.Pass(9.9);
        Assert.Empty(match.SentTo<SeatControlChanged>(match.B));

        match.Pass(0.1);

        // The turn of A ran out at the same moment and the bot decides instead.
        var change = new SeatControlChanged(match.Id, 0, SeatController.Bot, 120_000);
        Assert.Equal([change], match.SentTo<SeatControlChanged>(match.A));
        Assert.Equal([change], match.SentTo<SeatControlChanged>(match.B));
        Assert.Equal(0, module.Bot.Decisions);
        for (var decisions = 1; decisions <= 3; decisions++)
        {
            match.Pass(1.5);
            Assert.Equal(decisions, module.Bot.Decisions);
        }
        Assert.NotNull(match.PromptOf(match.B));

        // No more warnings for a player who is already replaced.
        await match.PlayTurnAsync(match.B);
        match.Pass(60);
        Assert.Single(match.SentTo<InactivityWarning>(match.A));
    }

    [Theory]
    [InlineData("confirm")]
    [InlineData("join")]
    [InlineData("act")]
    public async Task Sign_of_presence_cancels_the_warning(string sign)
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        match.Pass(14);
        await match.PlayTurnAsync(match.B);
        var snapshots = match.SentTo<MatchSnapshot>(match.A).Count;

        if (sign == "confirm") Assert.Null(await match.ConfirmAsync(match.A));
        if (sign == "join") Assert.Null(await match.JoinAsync(match.A));
        if (sign == "act") await match.ActAsync(match.A, FakeRules.Secret);
        // A snapshot would cut off the animations of a player who never lost control.
        Assert.Equal(sign == "join" ? 1 : 0, match.SentTo<MatchSnapshot>(match.A).Count - snapshots);

        match.Pass(9);
        await match.PlayTurnAsync(match.A);
        match.Pass(9);
        await match.PlayTurnAsync(match.B);
        match.Pass(9);
        await match.PlayTurnAsync(match.A);
        match.Pass(9);
        Assert.Empty(match.SentTo<SeatControlChanged>(match.A));
    }

    [Fact]
    public async Task Player_regains_control_from_the_bot_in_the_middle_of_their_turn()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);
        // The bot rolls.
        match.Pass(1.5);
        Assert.Null(match.PromptOf(match.A));

        Assert.Null(await match.ConfirmAsync(match.A));

        var change = new SeatControlChanged(match.Id, 0, SeatController.Player);
        Assert.Equal(change, match.SentTo<SeatControlChanged>(match.A)[^1]);
        Assert.Equal(change, match.SentTo<SeatControlChanged>(match.B)[^1]);
        var snapshot = Assert.IsType<MatchSnapshot>(match.SentTo(match.A)[^1]);
        Assert.Equal(10_000, snapshot.TurnTimeLeftMs);
        match.Pass(5);
        Assert.Equal(1, module.Bot.Decisions);
        await match.ActAsync(match.A, MoveA, new EndTurn());
    }

    [Fact]
    public async Task Player_regains_control_while_the_opponent_is_deciding()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);
        match.Pass(1.5);
        match.Pass(1.5);
        match.Pass(1.5);

        await match.JoinAsync(match.A);
        Assert.Equal(SeatController.Player, match.SentTo<MatchSnapshot>(match.A)[^1].Seats[0].Controller);
        await match.PlayTurnAsync(match.B);

        await match.PlayTurnAsync(match.A);
        Assert.Equal(3, module.Bot.Decisions);
    }

    [Fact]
    public async Task Action_sent_just_as_the_bot_takes_over_still_counts()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);

        await match.ActAsync(match.A, new RollDice());

        Assert.Equal(new SeatControlChanged(match.Id, 0, SeatController.Player), match.SentTo<SeatControlChanged>(match.B)[^1]);
        match.Pass(10);
        Assert.Equal(0, module.Bot.Decisions);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Failing_bot_does_not_stop_the_match(bool throws)
    {
        await using var module = await StartModuleAsync();
        module.Bot.OnChoose = (_, _) => throws ? throw new InvalidOperationException("Broken on purpose.") : new CurePawn(default);
        var match = await StartWithBotForAAsync(module);

        match.Pass(1.5);
        match.Pass(1.5);
        match.Pass(1.5);

        Assert.NotNull(match.PromptOf(match.B));
    }

    [Fact]
    public async Task Match_abandoned_by_both_players_ends_after_the_time_to_return_without_a_reward()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.CreateAsync(module);

        for (var i = 0; i < 240 && match.SentTo<MatchEnded>(match.A).Count == 0; i++) match.Pass(1);

        var completed = await module.WaitForAsync<Contracts.Server.MatchCompleted>();
        Assert.Equal(MatchEndReason.PlayersLeft, completed.Reason);
        Assert.Equal([match.A, match.B], completed.Forfeited.OrderBy(player => player == match.B));
    }

    private Task<TestModule> StartModuleAsync() => TestModule.StartAsync(database.ConnectionString);

    /// <summary>The bot has just taken over from A, whose turn it is.</summary>
    private static async Task<TestMatch> StartWithBotForAAsync(TestModule module)
    {
        var match = await TestMatch.StartAsync(module);
        match.Pass(14);
        match.Pass(9);
        await match.PlayTurnAsync(match.B);
        match.Pass(10);
        match.Pass(9);
        await match.PlayTurnAsync(match.B);
        match.Pass(2);
        Assert.Single(match.SentTo<SeatControlChanged>(match.A));
        Assert.Equal(0, module.Bot.Decisions);
        return match;
    }
}
