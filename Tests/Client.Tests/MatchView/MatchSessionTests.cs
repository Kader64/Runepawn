using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class MatchSessionTests : IDisposable
{
    private static readonly MatchId Match = MatchId.New();
    private static readonly PawnRef Own = new(0, 0);
    private static readonly LegalAction Roll = new(new RollDice(), null, []);

    private readonly FakeMatchServer _server = new() { Active = Result<ActiveMatchResponse>.Ok(new(Match)) };
    private readonly FakeBus _bus = new();
    private readonly FakeStage _stage = new();
    private readonly FakeHud _hud;
    private readonly MatchSession _session;
    private long _now = 1000;
    private bool _left;

    public MatchSessionTests()
    {
        _hud = new FakeHud(_stage);
        _session = new MatchSession(_server, _server, _bus, _stage, _hud, () => _left = true, () => _movesAlone, () => _now);
    }

    private bool _movesAlone = true;

    public void Dispose() => _session.Dispose();

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Recorded_match_plays_back_without_a_server(int seat)
    {
        var messages = RecordedMatch.Load(Path.Combine(FindRoot(), "Client", "Tests", "MatchView"), seat);
        var first = (MatchSnapshot)messages[0];
        _server.Active = Result<ActiveMatchResponse>.Ok(new(first.Match));
        _server.OnJoin = () => _bus.Publish(first);
        await _session.StartAsync();
        Finish();

        foreach (var message in messages.Skip(1))
        {
            _bus.Publish(message);
            Finish();
            if (message is not MatchUpdate update) continue;
            var actions = update.Prompt?.LegalActions ?? [];
            if (TurnInput.OnlyMoveOf(actions) is { } move)
            {
                Assert.Equal((update.Prompt!.ActionNumber, move), _server.Submitted[^1]);
                Assert.Empty(_hud.LegalActions);
            }
            else Assert.Equal(actions, _hud.LegalActions);
        }

        Assert.Empty(_stage.Corrections);
        Assert.Contains("ability eternal_flame", _stage.Played);
        // A stack of the Phoenix is not a rebirth.
        Assert.DoesNotContain("ability rebirth", _stage.Played);
        Assert.Contains("reborn", _stage.Played);
        Assert.Equal(1, _server.Joins);
        Assert.Equal([first.View.ActiveSeat], _hud.Intros);
        Assert.False(_hud.IsUncovered);
        Assert.Equal((((MatchEnded)messages[^1]).WinnerSeat, MatchEndReason.AllPawnsHome), _hud.Result);
        Assert.Equal(Board.PawnsPerPlayer, _stage.Pawns.Count(p => p.Key.Seat == _hud.Result!.Value.Winner && p.Value.Zone == PawnZone.Home));
    }

    [Fact]
    public async Task Player_who_leaves_goes_to_the_menu_without_a_result()
    {
        await _session.StartAsync();
        _server.OnLeave = () => _bus.Publish(new MatchEnded(Match, [1, 0], MatchEndReason.PlayersLeft));

        await _session.LeaveAsync();

        Assert.True(_left);
        Assert.Null(_hud.Result);
    }

    [Fact]
    public async Task Failed_leaving_keeps_the_player_in_the_match()
    {
        _server.LeaveResult = Result.Fail(ErrorCode.NoConnection);
        await _session.StartAsync();

        await _session.LeaveAsync();

        Assert.False(_left);
        Assert.Equal([ErrorCode.NoConnection], _hud.Errors);

        _server.LeaveResult = Result.Ok;
        await _session.LeaveAsync();
        Assert.True(_left);
    }

    [Fact]
    public async Task Without_a_match_the_player_returns_to_the_menu()
    {
        _server.Active = Result<ActiveMatchResponse>.Ok(new((MatchId?)null));

        await _session.StartAsync();

        Assert.True(_left);
        Assert.Equal(0, _server.Joins);
    }

    [Fact]
    public async Task Failed_loading_can_be_repeated()
    {
        _server.Active = Result<ActiveMatchResponse>.Fail(ErrorCode.ServerUnavailable);
        await _session.StartAsync();
        Assert.Equal(MatchProblem.LoadFailed, _hud.Problem);

        _server.Active = Result<ActiveMatchResponse>.Ok(new(Match));
        await _session.EnterAsync();

        Assert.Null(_hud.Problem);
        Assert.Equal(1, _server.Joins);
    }

    [Fact]
    public async Task Intro_keeps_its_speed_when_the_first_turn_is_already_waiting()
    {
        await _session.StartAsync();
        _bus.Publish(new MatchSnapshot(Match, [], View(1), 0, 20_000, null));
        _bus.Publish(Update(1, View(1), null, new GameStarted(0), new DiceRolled(1, 4, false)));

        Assert.Equal([0], _hud.Intros);
        Assert.Equal(1, _stage.Speed);
        Finish();
        Assert.Equal([0], _hud.Intros);
        Assert.Equal(["roll 4"], _stage.Played);
    }

    [Fact]
    public async Task Updates_play_in_order_and_the_player_acts_only_after_the_last_one()
    {
        await EnterAsync();

        _bus.Publish(Update(11, View(3), Prompt(2), new DiceRolled(1, 4, false)));
        _bus.Publish(Update(12, View(4), Prompt(3), new DiceRolled(0, 5, false)));

        Assert.Equal(["roll 4"], _stage.Played);
        Assert.Equal(MatchTuning.CatchUpSpeed, _stage.Speed);
        Assert.Empty(_hud.LegalActions);

        Finish();
        Assert.Equal(["roll 4", "roll 5"], _stage.Played);
        Assert.Equal(1, _stage.Speed);
        Assert.Equal([Roll], _hud.LegalActions);
        await _session.SubmitAsync(Roll.Action);
        Assert.Equal([(3, Roll.Action)], _server.Submitted);
    }

    [Fact]
    public async Task Turn_time_counts_from_the_arrival_of_the_message()
    {
        await EnterAsync();
        _now = 5000;
        _bus.Publish(Update(11, View(3), null, new DiceRolled(1, 4, false)));
        _now = 9000;
        Finish();

        Assert.Equal(5000 + 15_000, _hud.TurnEndsAt);
    }

    [Fact]
    public async Task Gap_in_events_fetches_the_state_again()
    {
        await EnterAsync();

        _bus.Publish(Update(13, View(3), null, new DiceRolled(1, 4, false)));

        Assert.Empty(_stage.Played);
        Assert.Equal(2, _server.Joins);
    }

    [Fact]
    public async Task Known_events_are_not_played_again()
    {
        await EnterAsync();

        _bus.Publish(Update(10, View(3), null, new DiceRolled(1, 1, false)));
        _bus.Publish(Update(10, View(3), null, new DiceRolled(1, 1, false), new DiceRolled(1, 2, false)));
        Finish();

        Assert.Equal(["roll 2"], _stage.Played);
        Assert.Equal(1, _server.Joins);
    }

    [Fact]
    public async Task Snapshot_stops_old_animations()
    {
        await EnterAsync();
        _bus.Publish(Update(11, View(3), null, new DiceRolled(1, 1, false), new DiceRolled(1, 2, false)));

        _bus.Publish(Snapshot(View(9), 40, Prompt(8)));
        Finish();

        Assert.Equal(["roll 1"], _stage.Played);
        Assert.Equal(9, _hud.View!.TurnNumber);
        Assert.Equal([Roll], _hud.LegalActions);
    }

    [Fact]
    public async Task One_decision_is_sent_once()
    {
        await EnterAsync();
        var reply = new TaskCompletionSource<Result>();
        _server.SubmitResult = () => reply.Task;

        var sending = _session.SubmitAsync(Roll.Action);
        await _session.SubmitAsync(Roll.Action);
        Assert.Empty(_hud.LegalActions);
        reply.SetResult(Result.Ok);
        await sending;

        Assert.Single(_server.Submitted);
        Assert.Empty(_hud.LegalActions);
    }

    [Fact]
    public async Task Next_decision_may_arrive_before_the_reply()
    {
        await EnterAsync();
        var reply = new TaskCompletionSource<Result>();
        _server.SubmitResult = () => reply.Task;

        var sending = _session.SubmitAsync(Roll.Action);
        _bus.Publish(Update(11, View(2), Prompt(2), new DiceRolled(0, 6, false)));
        Finish();
        reply.SetResult(Result.Ok);
        await sending;

        Assert.Equal([Roll], _hud.LegalActions);
    }

    [Fact]
    public async Task Action_can_be_repeated_after_a_lost_connection()
    {
        await EnterAsync();
        _server.SubmitResult = () => Task.FromResult(Result.Fail(ErrorCode.NoConnection));
        await _session.SubmitAsync(Roll.Action);
        Assert.Equal([ErrorCode.NoConnection], _hud.Errors);
        Assert.Equal([Roll], _hud.LegalActions);

        _server.SubmitResult = () => Task.FromResult(Result.Ok);
        await _session.SubmitAsync(Roll.Action);

        Assert.Equal([1L, 1L], _server.Submitted.Select(s => s.Number));
    }

    [Fact]
    public async Task Rejected_action_fetches_the_state_again()
    {
        await EnterAsync();
        _server.SubmitResult = () => Task.FromResult(Result.Fail(ErrorCode.IllegalAction));

        await _session.SubmitAsync(Roll.Action);

        Assert.Equal(2, _server.Joins);
    }

    [Fact]
    public async Task Return_button_removes_the_inactivity_warning()
    {
        await EnterAsync();
        _bus.Publish(new InactivityWarning(Match, 30_000));
        Assert.Equal(_now + 30_000, _hud.WarningEndsAt);

        await _session.ConfirmPresenceAsync();

        Assert.Equal(1, _server.Confirmations);
        Assert.Null(_hud.WarningEndsAt);
    }

    [Fact]
    public async Task Any_action_also_confirms_presence()
    {
        await EnterAsync();
        _bus.Publish(new InactivityWarning(Match, 30_000));

        await _session.SubmitAsync(Roll.Action);

        Assert.Equal(1, _server.Confirmations);
    }

    [Fact]
    public async Task Bot_replaces_the_warning()
    {
        await EnterAsync();
        _bus.Publish(new InactivityWarning(Match, 30_000));

        _bus.Publish(new SeatControlChanged(Match, 0, SeatController.Bot));

        Assert.Null(_hud.WarningEndsAt);
        Assert.Equal(SeatController.Bot, _hud.Controllers[0]);
    }

    [Fact]
    public async Task Player_who_returns_too_late_goes_to_the_menu()
    {
        await EnterAsync();
        _bus.Publish(new SeatControlChanged(Match, 0, SeatController.Bot, 120_000));
        _server.Active = Result<ActiveMatchResponse>.Ok(new((MatchId?)null));

        await _session.CheckStillActiveAsync();

        Assert.True(_left);
        Assert.Null(_hud.Problem);
    }

    [Fact]
    public async Task Connection_that_was_given_up_opens_the_way_to_the_menu()
    {
        await EnterAsync();
        _server.Active = Result<ActiveMatchResponse>.Fail(ErrorCode.UnsupportedVersion);

        _bus.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
        Assert.Null(_hud.Problem);
        _bus.Publish(new ConnectionStateChanged(ConnectionState.Disconnected));

        Assert.Equal(MatchProblem.LoadFailed, _hud.Problem);
    }

    [Fact]
    public async Task Retry_after_the_match_is_over_leads_to_the_menu()
    {
        _server.Active = Result<ActiveMatchResponse>.Fail(ErrorCode.NoConnection);
        await _session.StartAsync();
        _server.Active = Result<ActiveMatchResponse>.Ok(new((MatchId?)null));

        await _session.EnterAsync();

        Assert.True(_left);
    }

    [Fact]
    public async Task Match_that_ended_offline_leads_to_the_menu()
    {
        await EnterAsync();
        _bus.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
        Assert.False(_hud.Online);
        _server.Active = Result<ActiveMatchResponse>.Ok(new((MatchId?)null));

        _bus.Publish(new ConnectionStateChanged(ConnectionState.Connected));

        Assert.True(_hud.Online);
        Assert.True(_left);
    }

    [Fact]
    public async Task Result_waits_for_the_last_move()
    {
        await EnterAsync();
        _bus.Publish(Update(11, View(3), null, new DiceRolled(1, 4, false), new PlayerFinished(1, 1)));
        _bus.Publish(new MatchEnded(Match, [1, 0], MatchEndReason.AllPawnsHome));
        Assert.Null(_hud.Result);

        Finish();

        Assert.Equal((1, MatchEndReason.AllPawnsHome), _hud.Result);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task End_shows_the_home_of_the_winner_until_the_player_skips_it(bool skips)
    {
        await EnterAsync();
        var view = View(3);
        var winner = new SeatState(1, Commanders.Oracle, null, [new PawnState(new(1, 0), PawnTypes.Wolf, new(PawnZone.Home, 3), Board.HomeSteps, null, false, [])]);
        view = view with { Seats = [.. view.Seats, winner] };
        _bus.Publish(Update(11, view, null, new DiceRolled(1, 4, false)));
        Finish();
        _bus.Publish(new MatchEnded(Match, [1, 0], MatchEndReason.RoundLimit));

        Assert.Equal("time up", _stage.Played[^1]);
        Assert.Null(_hud.Ending);
        if (skips) _session.SkipEnding();
        Finish();

        Assert.Equal(skips ? null : new MatchEnding(ResultLook.Defeat, Place: 2, Seat: 1, IsTimeUp: true), _hud.Ending);
        Assert.Equal(!skips, _stage.Played.Contains("ending 1"));
        Assert.Equal((1, MatchEndReason.RoundLimit), _hud.Result);
    }

    [Fact]
    public async Task Messages_of_another_match_are_ignored()
    {
        await EnterAsync();

        _bus.Publish(new MatchEnded(MatchId.New(), [1, 0], MatchEndReason.AllPawnsHome));
        Finish();

        Assert.Null(_hud.Result);
    }

    [Fact]
    public async Task Closed_screen_listens_to_nothing()
    {
        await EnterAsync();

        _session.Dispose();

        Assert.Equal(0, _bus.Subscriptions);
    }

    [Fact]
    public async Task Only_possible_move_is_made_after_a_moment()
    {
        await EnterAsync();
        var move = new MovePawn(Own);
        _bus.Publish(Update(11, View(2), new ActionPrompt(2, [new(move, null, [])]), new DiceRolled(0, 6, false)));
        _stage.Timeline.Advance(1);
        Assert.Empty(_server.Submitted);

        Finish();

        Assert.Equal([(2, move)], _server.Submitted);
    }

    [Fact]
    public async Task Only_possible_move_waits_for_a_player_who_did_not_turn_it_on()
    {
        _movesAlone = false;
        await EnterAsync();
        var move = new LegalAction(new MovePawn(Own), null, []);
        _bus.Publish(Update(11, View(2), new ActionPrompt(2, [move]), new DiceRolled(0, 6, false)));

        Finish();

        Assert.Empty(_server.Submitted);
        Assert.Equal([move], _hud.LegalActions);
    }

    [Fact]
    public async Task Tap_before_the_only_move_sends_it_once()
    {
        await EnterAsync();
        var move = new MovePawn(Own);
        _bus.Publish(Update(11, View(2), new ActionPrompt(2, [new(move, null, [])]), new DiceRolled(0, 6, false)));
        _stage.Timeline.Advance(1);

        await _session.SubmitAsync(move);
        Finish();

        Assert.Equal([(2, move)], _server.Submitted);
    }

    [Fact]
    public async Task Only_move_does_not_answer_for_a_player_who_was_warned()
    {
        await EnterAsync();
        _bus.Publish(new InactivityWarning(Match, 30_000));
        _bus.Publish(Update(11, View(2), new ActionPrompt(2, [new(new MovePawn(Own), null, [])]), new DiceRolled(0, 6, false)));

        Finish();

        Assert.Empty(_server.Submitted);
        Assert.Equal(0, _server.Confirmations);
    }

    private async Task EnterAsync()
    {
        _server.OnJoin = () =>
        {
            _server.OnJoin = null;
            _bus.Publish(Snapshot(View(2), 10, Prompt(1)));
        };
        await _session.StartAsync();
        Finish();
        Assert.Equal([Roll], _hud.LegalActions);
    }

    /// <summary>Lets all animations end.</summary>
    private void Finish()
    {
        for (var i = 0; i < 50; i++) _stage.Timeline.Advance(100);
    }

    private static ActionPrompt Prompt(long number) => new(number, [Roll]);

    private static MatchSnapshot Snapshot(GameView view, long lastEvent, ActionPrompt? prompt) => new(Match,
        [
            new(0, new PlayerSummary(PlayerId.New(), "A"), SeatController.Player),
            new(1, new PlayerSummary(PlayerId.New(), "B"), SeatController.Player),
        ], view, lastEvent, 20_000, prompt);

    private static MatchUpdate Update(long first, GameView view, ActionPrompt? prompt, params GameEvent[] events) =>
        new(Match, first, events, view, 15_000, prompt);

    private static GameView View(int turn) => new(0, 0, turn, TurnPhase.BeforeRoll, null,
        [new SeatState(0, Commanders.Oracle, 1, [new PawnState(Own, PawnTypes.Wolf, new(PawnZone.StartBase, 0), null, null, false, [])])], [], []);

    private static string FindRoot()
    {
        var directory = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(directory, "Runepawn.slnx")))
            directory = Path.GetDirectoryName(directory) ?? throw new DirectoryNotFoundException("Runepawn.slnx");
        return directory;
    }
}
