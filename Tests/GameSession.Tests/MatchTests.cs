using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>Creating the match, taking actions, what each player sees, and the result.</summary>
public sealed class MatchTests(Database database) : IClassFixture<Database>
{
    private static readonly MovePawn MoveA = new(new PawnRef(0, 0));

    [Fact]
    public async Task First_turn_starts_when_both_players_have_joined()
    {
        await using var module = await StartModuleAsync();
        module.StartingSeat = 1;
        var match = await TestMatch.CreateAsync(module);
        Assert.Equal([new MatchReady(match.Id)], match.SentTo(match.A));
        Assert.Equal(match.Id, (await module.Service.GetActiveMatchAsync(match.B)).Match);

        await match.JoinAsync(match.B);
        var snapshot = Assert.Single(match.SentTo<MatchSnapshot>(match.B));
        Assert.Null(snapshot.Prompt);
        Assert.Equal(0, snapshot.LastEventNumber);
        Assert.Equal([match.A, match.B], snapshot.Seats.Select(seat => seat.Player.Player));

        await match.JoinAsync(match.A);
        foreach (var player in new[] { match.A, match.B })
        {
            var update = Assert.Single(match.SentTo<MatchUpdate>(player));
            Assert.Equal(1, update.FirstEventNumber);
            Assert.Equal([new GameStarted(1), new TurnStarted(1, 1, 1)], update.Events);
            Assert.Equal(19_000, update.TurnTimeLeftMs);
        }
        Assert.Null(match.PromptOf(match.A));
        Assert.Equal(1, match.PromptOf(match.B)!.ActionNumber);
    }

    [Fact]
    public async Task First_turn_does_not_wait_long_for_a_missing_player()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.CreateAsync(module);
        await match.JoinAsync(match.A);

        match.Pass(9.9);
        Assert.Equal(ErrorCode.NotYourTurn, await match.SubmitAsync(match.A, 1, new RollDice()));
        match.Pass(0.1);

        Assert.NotNull(match.PromptOf(match.A));
    }

    [Theory]
    [InlineData("loadout")]
    [InlineData("player")]
    [InlineData("rules")]
    [InlineData("busy")]
    public async Task Failure_to_create_the_match_is_published(string reason)
    {
        await using var module = await StartModuleAsync();
        var match = new TestMatch(module);
        if (reason == "loadout") module.PlayersWithoutLoadout.Add(match.B);
        if (reason == "player") module.UnknownPlayers.Add(match.B);
        if (reason == "rules") module.Rules.IsBroken = true;
        if (reason == "busy") await module.FindMatchAsync(new MatchFound(MatchId.New(), [match.B, PlayerId.New()]));
        var sent = module.Sent.Count;

        await module.FindMatchAsync(match.Found);

        var failed = Assert.IsType<MatchCreationFailed>(Assert.Single(module.Published));
        Assert.Equal((match.Id, ErrorCode.MatchCreationFailed), (failed.Match, failed.Error.Code));
        Assert.Equal(match.Found.Players, failed.Players);
        Assert.Equal(sent, module.Sent.Count);
        Assert.Null((await module.Service.GetActiveMatchAsync(match.A)).Match);
    }

    [Fact]
    public async Task Server_rolls_the_dice_and_both_players_see_it()
    {
        await using var module = await StartModuleAsync();
        module.Dice.Enqueue(4);
        var match = await TestMatch.StartAsync(module);

        await match.ActAsync(match.A, new RollDice());

        Assert.Equal(new DiceRolled(0, 4, false), match.EventsOf(match.A)[^1]);
        Assert.Equal(new DiceRolled(0, 4, false), match.EventsOf(match.B)[^1]);
        Assert.Equal(2, match.PromptOf(match.A)!.ActionNumber);
        Assert.Null(match.PromptOf(match.B));
    }

    [Fact]
    public async Task Repeated_action_runs_once()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);

        Assert.Null(await match.SubmitAsync(match.A, 1, new RollDice()));
        var sent = module.Sent.Count;
        Assert.Null(await match.SubmitAsync(match.A, 1, new RollDice()));

        Assert.Equal(sent, module.Sent.Count);
    }

    [Fact]
    public async Task Repeated_calls_at_the_same_moment_run_once()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);

        var results = await Task.WhenAll(Enumerable.Range(0, 50)
            .Select(_ => Task.Run(() => match.SubmitAsync(match.A, 1, new RollDice()))));

        Assert.All(results, Assert.Null);
        Assert.Single(match.EventsOf(match.B).OfType<DiceRolled>());
    }

    [Fact]
    public async Task Wrong_actions_are_refused_and_change_nothing()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        var sent = module.Sent.Count;

        Assert.Equal(ErrorCode.NotYourTurn, await match.SubmitAsync(match.B, 1, new RollDice()));
        Assert.Equal(ErrorCode.IllegalAction, await match.SubmitAsync(match.A, 1, MoveA));
        Assert.Equal(ErrorCode.InvalidRequest, await match.SubmitAsync(match.A, 2, new RollDice()));
        Assert.Equal(ErrorCode.InvalidRequest, await match.SubmitAsync(match.A, 0, new RollDice()));
        Assert.Equal(ErrorCode.NotMatchParticipant, await match.SubmitAsync(PlayerId.New(), 1, new RollDice()));
        Assert.Equal(ErrorCode.NotMatchParticipant, await match.JoinAsync(PlayerId.New()));
        Assert.Equal(ErrorCode.MatchNotFound, await new TestMatch(module).JoinAsync(match.A));

        Assert.Equal(sent, module.Sent.Count);
        Assert.Null(await match.SubmitAsync(match.A, 1, new RollDice()));
    }

    [Fact]
    public async Task Hidden_event_is_not_revealed_by_a_message_or_by_numbering()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        var before = match.SentTo(match.B).Count;

        await match.ActAsync(match.A, FakeRules.Secret);
        Assert.IsType<AbilityUsed>(match.EventsOf(match.A)[^1]);
        Assert.Equal(before, match.SentTo(match.B).Count);

        await match.ActAsync(match.A, new RollDice());
        Assert.Equal(4, match.SentTo<MatchUpdate>(match.A)[^1].FirstEventNumber);
        Assert.Equal(3, match.SentTo<MatchUpdate>(match.B)[^1].FirstEventNumber);
    }

    [Fact]
    public async Task Returning_player_gets_the_current_state_and_the_same_prompt()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        await match.ActAsync(match.A, new RollDice());
        var prompt = match.PromptOf(match.A);
        match.Pass(5);

        await match.JoinAsync(match.A);

        var snapshot = match.SentTo<MatchSnapshot>(match.A)[^1];
        Assert.Equal((3, 10_000), (snapshot.LastEventNumber, snapshot.TurnTimeLeftMs));
        Assert.Equal(TurnPhase.ChooseMove, snapshot.View.Phase);
        Assert.Equal(prompt!.ActionNumber, snapshot.Prompt!.ActionNumber);
    }

    [Fact]
    public async Task Finished_match_is_saved_and_published()
    {
        await using var module = await StartModuleAsync();
        foreach (var roll in new[] { 6, 6, 6, 2 }) module.Dice.Enqueue(roll);
        var match = await TestMatch.StartAsync(module);
        for (var i = 0; i < 4; i++) await match.ActAsync(match.A, new RollDice(), MoveA);

        foreach (var player in new[] { match.A, match.B })
        {
            Assert.IsType<PlayerFinished>(match.EventsOf(player)[^1]);
            AssertEnded(match.SentTo(player)[^1], [0, 1], MatchEndReason.AllPawnsHome);
            Assert.Null((await module.Service.GetActiveMatchAsync(player)).Match);
        }

        var completed = await module.WaitForAsync<MatchCompleted>();
        Assert.Equal((match.Id, match.A, MatchEndReason.AllPawnsHome), (completed.Match, completed.Winner, completed.Reason));
        Assert.Equal([match.A, match.B], completed.Players);

        // The match is no longer in memory, so these answers come from the saved result.
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.JoinAsync(match.B));
        Assert.Equal(ErrorCode.NotMatchParticipant, await match.JoinAsync(PlayerId.New()));

        await module.FindMatchAsync(new MatchFound(MatchId.New(), [match.B, match.A]));
        Assert.NotNull((await module.Service.GetActiveMatchAsync(match.A)).Match);
    }

    [Fact]
    public async Task Result_says_what_each_player_did_until_they_left()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module, players: 3);
        var (own, enemy) = (new PawnRef(0, 0), new PawnRef(1, 0));

        module.Rules.WithNextMove.AddRange([Captured(enemy, own), Captured(own, own), new PawnReachedHome(own)]);
        await match.PlayTurnAsync(match.A);
        await match.LeaveAsync(match.A);
        module.Rules.WithNextMove.AddRange([Captured(own, enemy), Captured(enemy, own)]);
        await match.PlayTurnAsync(match.B);
        await match.LeaveAsync(match.B);
        await match.LeaveAsync(match.C);

        var completed = await module.WaitForAsync<MatchCompleted>();
        Assert.Equal((GameMode.FourPlayers, 1), (completed.Mode, completed.Rounds));
        Assert.Equal(
            [(match.A, 1, 1, 1), (match.B, 1, 2, 0), (match.C, 0, 0, 0)],
            completed.Results.Select(result => (result.Player, result.Captured, result.Lost, result.Home)));
        Assert.All(completed.Results, result =>
        {
            Assert.Equal(Commanders.Oracle, result.Commander);
            Assert.Equal(4, result.Pawns.Count);
        });

        static PawnCaptured Captured(PawnRef pawn, PawnRef by) => new(pawn, default, by, CaptureCause.Move);
    }

    [Fact]
    public async Task Archive_has_the_saved_matches_but_not_the_aborted_ones()
    {
        await using var own = new OwnDatabase();
        await own.Database.InitializeAsync();
        await using var module = await TestModule.StartAsync(own.Database.ConnectionString);
        var match = await TestMatch.StartAsync(module, players: 1, bots: 2);
        await match.LeaveAsync(match.A);
        await module.WaitForAsync<MatchCompleted>();
        var (old, a, b) = (Guid.NewGuid(), PlayerId.New(), PlayerId.New());
        await own.Database.ExecuteAsync($"""
            INSERT INTO game_session.matches VALUES
                ('{old}', '{"{" + a + "," + b + "}"}', '{b}', 'PlayersLeft', '2026-12-01', '2026-12-02', NULL),
                ('{Guid.NewGuid()}', '{"{" + a + "," + b + "}"}', NULL, 'Aborted', '2026-12-01', '2026-12-02', NULL)
            """);

        var saved = new List<SavedMatch>();
        await foreach (var one in module.Archive.GetMatchesAsync()) saved.Add(one);

        Assert.Equal([new MatchId(old), match.Id], saved.Select(one => one.Match));
        Assert.Equal((GameMode.Duel1v1, b), (saved[0].Mode, saved[0].Winner));
        Assert.Empty(saved[0].Places);
        Assert.Equal((GameMode.BotMatch, null), (saved[1].Mode, saved[1].Winner));
        Assert.Equal([null, null, match.A], saved[1].Places);
    }

    [Fact]
    public async Task Error_in_the_rules_ends_the_match_without_a_winner()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        module.Rules.IsBroken = true;

        Assert.Equal(ErrorCode.Unknown, await match.SubmitAsync(match.A, 1, new RollDice()));

        AssertEnded(match.SentTo(match.B)[^1], [], MatchEndReason.Aborted);
        Assert.Null((await module.WaitForAsync<MatchCompleted>()).Winner);
        Assert.Equal(ErrorCode.MatchAlreadyEnded, await match.JoinAsync(match.A));
    }

    [Fact]
    public async Task Players_are_released_also_when_the_result_cannot_be_saved()
    {
        await using var own = new OwnDatabase();
        await own.Database.InitializeAsync();
        await using var module = await TestModule.StartAsync(own.Database.ConnectionString);
        var match = await TestMatch.StartAsync(module);
        await own.Database.ExecuteAsync("DROP TABLE game_session.matches");
        module.Rules.IsBroken = true;

        await match.SubmitAsync(match.A, 1, new RollDice());

        Assert.Equal(match.Id, (await module.WaitForAsync<MatchCompleted>()).Match);
    }

    [Fact]
    public async Task Player_with_a_stuck_connection_does_not_stop_the_opponent()
    {
        await using var module = await StartModuleAsync();
        var match = await TestMatch.StartAsync(module);
        var gate = new TaskCompletionSource();
        module.OnSend = player => player == match.B ? gate.Task : Task.CompletedTask;

        await match.ActAsync(match.A, new RollDice(), MoveA);
        Assert.IsType<DiceRolled>(match.EventsOf(match.B)[^1]);
        Assert.IsType<PawnMoved>(match.EventsOf(match.A)[^1]);

        gate.SetResult();
        Assert.IsType<PawnMoved>(match.EventsOf(match.B)[^1]);
    }

    private static void AssertEnded(ServerMessage message, IReadOnlyList<int> places, MatchEndReason reason)
    {
        var ended = Assert.IsType<MatchEnded>(message);
        Assert.Equal(places, ended.Places);
        Assert.Equal(reason, ended.Reason);
    }

    private Task<TestModule> StartModuleAsync() => TestModule.StartAsync(database.ConnectionString);

    private sealed class OwnDatabase : IAsyncDisposable
    {
        public Database Database { get; } = new();
        public async ValueTask DisposeAsync() => await Database.DisposeAsync();
    }
}
