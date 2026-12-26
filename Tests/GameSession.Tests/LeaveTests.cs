using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>Players who leave for good, and what the others see.</summary>
public sealed class LeaveTests(Database database) : IClassFixture<Database>
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Leaving_a_match_of_two_gives_the_win_to_the_opponent(bool hasStarted)
    {
        await using var module = await StartModuleAsync();
        var match = hasStarted ? await TestMatch.StartAsync(module) : await TestMatch.CreateAsync(module);

        Assert.Null(await match.LeaveAsync(match.A));
        if (hasStarted)
        {
            // B may also play on.
            Assert.Empty(match.SentTo<MatchEnded>(match.B));
            Assert.Null(await match.LeaveAsync(match.B));
        }

        AssertEnded(match.SentTo(match.B)[^1], 1, 0);
        Assert.Empty(match.SentTo<MatchEnded>(match.A));
        var completed = await module.WaitForAsync<MatchCompleted>();
        Assert.Equal((match.B, MatchEndReason.PlayersLeft), (completed.Winner, completed.Reason));
        Assert.Equal([match.B, match.A], completed.Places);
        Assert.Equal([match.A], completed.Forfeited);
        Assert.Equal(
            [new PlayerLeftMatch(match.Id, match.A, HasFinished: false, AgainstPlayers: true, module.Clock.GetUtcNow(), GameMode.Duel1v1), completed],
            module.Published);
    }

    [Fact]
    public async Task Leaving_is_announced_before_the_reply()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);

        await match.LeaveAsync(match.B);

        Assert.IsType<PlayerLeftMatch>(Assert.Single(module.Published));
    }

    [Fact]
    public async Task Bot_plays_on_for_a_player_who_left_a_bigger_match()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);

        await match.LeaveAsync(match.A);
        var sent = match.SentTo(match.A).Count;
        Assert.Equal(new SeatControlChanged(match.Id, 0, SeatController.Bot), match.SentTo(match.B)[^1]);
        // Rolls, moves and ends the turn.
        for (var i = 0; i < 3; i++) match.Pass(1.5);

        Assert.Equal(3, module.Bot.Decisions);
        Assert.NotNull(match.PromptOf(match.B));
        Assert.Equal(sent, match.SentTo(match.A).Count);
    }

    [Fact]
    public async Task Player_who_left_cannot_come_back()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);
        await match.LeaveAsync(match.A);

        Assert.Null((await module.Service.GetActiveMatchAsync(match.A)).Match);
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.JoinAsync(match.A));
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.ConfirmAsync(match.A));
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.SubmitAsync(match.A, 1, new RollDice()));
        Assert.Null(await match.LeaveAsync(match.A));
        Assert.Single(module.Published);
    }

    [Fact]
    public async Task Player_who_left_can_play_another_match_while_the_first_one_goes_on()
    {
        await using var module = await StartModuleAsync();
        var first = await TestMatch.StartAsync(module, players: 3);
        await first.LeaveAsync(first.A);
        var second = new MatchFound(MatchId.New(), [first.A, PlayerId.New()]);
        await module.FindMatchAsync(second);

        // The end of the first match must not take the player out of the second one.
        await first.LeaveAsync(first.B);
        await first.LeaveAsync(first.C);
        await module.WaitForAsync<MatchCompleted>();

        Assert.Equal(second.Match, (await module.Service.GetActiveMatchAsync(first.A)).Match);
    }

    [Fact]
    public async Task Last_player_ends_the_match_and_wins()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);

        await match.LeaveAsync(match.C);
        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        await match.LeaveAsync(match.A);
        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        await match.LeaveAsync(match.B);
        await module.WaitForAsync<MatchCompleted>();

        Assert.DoesNotContain(module.Published.OfType<PlayerLeftMatch>(), left => left.Player == match.B);
        // The first to leave is the last.
        AssertEnded(match.SentTo(match.B)[^1], 1, 0, 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Win_of_the_bot_is_no_win_for_a_player_who_did_not_return(bool comesBack)
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);
        foreach (var roll in new[] { 6, 6, 6 }) module.Dice.Enqueue(roll);
        // The last pawn needs one more roll.
        for (var i = 0; i < 6; i++) match.Pass(1.5);
        module.Dice.Enqueue(2);
        if (comesBack)
        {
            Assert.Null(await match.ConfirmAsync(match.A));
            await match.ActAsync(match.A, new RollDice(), new MovePawn(new PawnRef(0, 1)));
        }
        else for (var i = 0; i < 2; i++) match.Pass(1.5);

        AssertEnded(match.SentTo(match.B)[^1], MatchEndReason.AllPawnsHome, 0, 1);
        Assert.Equal(comesBack ? [] : [match.A], (await module.WaitForAsync<MatchCompleted>()).Forfeited);
        Assert.Empty(module.Published.OfType<PlayerLeftMatch>());
    }

    [Fact]
    public async Task Player_who_is_away_when_the_opponent_leaves_gets_nothing_but_no_penalty()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);

        await match.LeaveAsync(match.B);

        Assert.Equal([match.B, match.A], (await module.WaitForAsync<MatchCompleted>()).Forfeited);
        Assert.Equal(match.B, Assert.Single(module.Published.OfType<PlayerLeftMatch>()).Player);
    }

    [Fact]
    public async Task First_turn_does_not_wait_for_a_player_who_left()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.CreateAsync(module, players: 3);
        await match.JoinAsync(match.A);
        await match.JoinAsync(match.B);

        await match.LeaveAsync(match.C);

        Assert.NotNull(match.PromptOf(match.A));
    }

    [Fact]
    public async Task Player_with_all_pawns_home_leaves_as_finished()
    {
        await using var module = await StartModuleAsync();
        module.Rules.FinishedSeat = 2;
        var match = await TestMatch.StartAsync(module, players: 3);

        await match.LeaveAsync(match.C);

        Assert.True(Assert.IsType<PlayerLeftMatch>(Assert.Single(module.Published)).HasFinished);
        Assert.Empty(match.SentTo<MatchEnded>(match.A));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Staying_away_until_the_end_counts_as_leaving(bool comesBack)
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        await match.PlayTurnAsync(match.A);
        // B does nothing for a turn and the 30 s of the warning.
        match.Pass(15);
        while (match.SentTo<SeatControlChanged>(match.A).Count == 0)
        {
            await match.PlayTurnAsync(match.A);
            match.Pass(15);
        }
        if (comesBack) await match.JoinAsync(match.B);

        while (match.SentTo<MatchEnded>(match.A).Count == 0)
        {
            if (match.PromptOf(match.A) is null)
            {
                if (comesBack) await match.PlayTurnAsync(match.B);
                else match.Pass(1.5);
                continue;
            }
            module.Dice.Enqueue(5);
            await match.ActAsync(match.A, new RollDice(), new MovePawn(new PawnRef(0, 0)));
            if (match.SentTo<MatchEnded>(match.A).Count == 0) await match.ActAsync(match.A, new EndTurn());
        }

        await module.WaitForAsync<MatchCompleted>();
        Assert.Equal(comesBack ? [] : [match.B], module.Published.OfType<PlayerLeftMatch>().Select(left => left.Player));
    }

    [Fact]
    public async Task Opponent_wins_a_duel_when_the_player_does_not_return_in_time()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);

        await PassWhilePlayingAsync(match, 119);
        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        await PassWhilePlayingAsync(match, 1);
        Assert.Equal(new SeatControlChanged(match.Id, 0, SeatController.Bot), match.SentTo<SeatControlChanged>(match.B)[^1]);
        await match.LeaveAsync(match.B);

        AssertEnded(match.SentTo(match.B)[^1], 1, 0);
        Assert.Equal([match.A], (await module.WaitForAsync<MatchCompleted>()).Forfeited);
        Assert.Equal(match.A, Assert.Single(module.Published.OfType<PlayerLeftMatch>()).Player);
        Assert.Null((await module.Service.GetActiveMatchAsync(match.A)).Match);
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.ConfirmAsync(match.A));
    }

    [Fact]
    public async Task Every_absence_gives_the_whole_time_to_return()
    {
        await using var module = await StartModuleAsync();
        var match = await StartWithBotForAAsync(module);
        await PassWhilePlayingAsync(match, 100);
        Assert.Null(await match.ConfirmAsync(match.A));

        // Long enough for the old time to run out, and for the bot to take over again.
        while (match.SentTo<SeatControlChanged>(match.B).Count < 3) await PassWhilePlayingAsync(match, 4);

        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        Assert.Equal(120_000, match.SentTo<SeatControlChanged>(match.B)[^1].ReturnTimeLeftMs);
    }

    [Fact]
    public async Task Match_of_more_players_goes_on_and_tells_that_nobody_returns()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);
        // Only A does nothing.
        while (match.SentTo<SeatControlChanged>(match.B).Count == 0) await PassWhilePlayingAsync(match, 4);

        await PassWhilePlayingAsync(match, 120);

        Assert.Equal(
            [new(match.Id, 0, SeatController.Bot, 120_000), new(match.Id, 0, SeatController.Bot)],
            match.SentTo<SeatControlChanged>(match.B));
        Assert.Empty(match.SentTo<MatchEnded>(match.B));
        Assert.Null((await module.Service.GetActiveMatchAsync(match.A)).Match);
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.JoinAsync(match.A));
    }

    [Fact]
    public async Task Last_player_does_not_play_on_against_bots()
    {
        await using var module = await StartModuleAsync();
        module.Rules.FinishedSeat = 2;
        var match = await TestMatch.StartAsync(module, players: 3);

        while (match.SentTo<MatchEnded>(match.B).Count == 0) await PassWhilePlayingAsync(match, 4);

        // C has brought the pawns home, A did not return, and B gets the place between them.
        AssertEnded(match.SentTo(match.B)[^1], 2, 1, 0);
        await module.WaitForAsync<MatchCompleted>();
        Assert.Equal(match.A, Assert.Single(module.Published.OfType<PlayerLeftMatch>()).Player);
    }

    [Fact]
    public async Task Match_against_bots_ends_without_a_penalty_when_the_player_does_not_return()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 1, bots: 1);

        // The bot takes over after a turn and the warning.
        for (var i = 0; i < 400 && module.Published.OfType<MatchCompleted>().FirstOrDefault() is null; i++) match.Pass(0.5);

        Assert.Null((await module.WaitForAsync<MatchCompleted>()).Winner);
        Assert.False(Assert.Single(module.Published.OfType<PlayerLeftMatch>()).AgainstPlayers);
    }

    [Fact]
    public async Task Last_player_who_plays_on_wins_even_if_the_bot_brings_its_pawns_home_first()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        await match.LeaveAsync(match.A);
        for (var i = 0; i < 4; i++) module.Dice.Enqueue(i < 3 ? 6 : 2);

        for (var i = 0; i < 8; i++) match.Pass(1.5);

        AssertEnded(match.SentTo(match.B)[^1], 1, 0);
        Assert.Equal([match.A], (await module.WaitForAsync<MatchCompleted>()).Forfeited);
    }

    [Fact]
    public async Task Last_player_who_stops_playing_wins_without_a_bot_in_their_place()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        await match.LeaveAsync(match.A);

        // The bot's turn, a turn of B, and the warning.
        for (var i = 0; i < 60 && match.SentTo<MatchEnded>(match.B).Count == 0; i++) match.Pass(1);

        AssertEnded(match.SentTo(match.B)[^1], 1, 0);
        Assert.Single(match.SentTo<InactivityWarning>(match.B));
        Assert.Equal([match.A], (await module.WaitForAsync<MatchCompleted>()).Forfeited);
        Assert.Equal(match.A, Assert.Single(module.Published.OfType<PlayerLeftMatch>()).Player);
    }

    [Fact]
    public async Task Wrong_requests_are_refused()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);

        Assert.Equal(ErrorCode.NotMatchParticipant, await match.LeaveAsync(PlayerId.New()));
        Assert.Equal(ErrorCode.MatchNotFound, await new TestMatch(module).LeaveAsync(match.A));
        await match.LeaveAsync(match.A);
        await match.LeaveAsync(match.B);
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.LeaveAsync(match.B));
    }

    [Fact]
    public async Task Player_who_left_is_last_even_if_the_bot_brings_their_pawns_home()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);
        await match.LeaveAsync(match.A);
        for (var i = 0; i < 4; i++) module.Dice.Enqueue(i < 3 ? 6 : 2);

        // With its extra rolls the bot finishes in one turn.
        for (var i = 0; i < 8; i++) match.Pass(1.5);
        Assert.Contains(new PlayerFinished(0, 1), match.EventsOf(match.B));
        Assert.Empty(match.SentTo<MatchEnded>(match.B));

        foreach (var roll in new[] { 6, 6, 6, 2 })
        {
            module.Dice.Enqueue(roll);
            await match.ActAsync(match.B, new RollDice(), new MovePawn(new PawnRef(1, 0)));
        }

        // Only C is left, so the match does not go on against the bot.
        AssertEnded(match.SentTo(match.C)[^1], MatchEndReason.AllPawnsHome, 1, 2, 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Leaving_a_match_against_bots_ends_it_and_is_not_against_players(int bots)
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 1, bots);

        Assert.Null(await match.LeaveAsync(match.A));

        Assert.False(Assert.Single(module.Published.OfType<PlayerLeftMatch>()).AgainstPlayers);
        Assert.Null((await module.WaitForAsync<MatchCompleted>()).Winner);
    }

    [Fact]
    public async Task Player_who_left_is_last_also_when_the_turns_run_out()
    {
        await using var module = await StartModuleAsync();
        module.Rules.LastTurn = 1;
        var match = await TestMatch.StartAsync(module, players: 3);
        // The rules would give C the first place.
        await match.LeaveAsync(match.C);

        await match.PlayTurnAsync(match.A);

        AssertEnded(match.SentTo(match.B)[^1], MatchEndReason.RoundLimit, 1, 0, 2);
        var completed = await module.WaitForAsync<MatchCompleted>();
        Assert.Equal((match.B, MatchEndReason.RoundLimit), (completed.Winner, completed.Reason));
        Assert.Equal([match.C], completed.Forfeited);
    }

    private static void AssertEnded(ServerMessage message, params int[] places) =>
        AssertEnded(message, MatchEndReason.PlayersLeft, places);

    private static void AssertEnded(ServerMessage message, MatchEndReason reason, params int[] places)
    {
        var ended = Assert.IsType<MatchEnded>(message);
        Assert.Equal(reason, ended.Reason);
        Assert.Equal(places, ended.Places);
    }

    /// <summary>B and C keep playing, slowly enough not to win meanwhile, and A does nothing.</summary>
    private static async Task PassWhilePlayingAsync(TestMatch match, int seconds)
    {
        for (var passed = 1; passed <= seconds; passed++)
        {
            match.Pass(1);
            if (passed % 4 != 0 && seconds > 1) continue;
            foreach (var player in match.Found.Players.Where(player => player != match.A))
            {
                if (match.SentTo<MatchEnded>(player).Count == 0 && match.PromptOf(player) is { } prompt)
                    await match.ActAsync(player, prompt.LegalActions.Select(legal => legal.Action).Last(action => action is not UseAbility));
            }
        }
    }

    private static async Task<TestMatch> StartWithBotForAAsync(TestModule module)
    {
        var match = await TestMatch.StartAsync(module);
        match.Pass(19);
        match.Pass(9);
        await match.PlayTurnAsync(match.B);
        match.Pass(15);
        match.Pass(4);
        await match.PlayTurnAsync(match.B);
        match.Pass(2);
        Assert.Equal(SeatController.Bot, Assert.Single(match.SentTo<SeatControlChanged>(match.A)).Controller);
        return match;
    }

    private Task<TestModule> StartModuleAsync() => TestModule.StartAsync(database.ConnectionString);
}
