using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>What keeps a match short: the end after 60 rounds, or 75 with more than 2 players.</summary>
public sealed class PaceTests
{
    private readonly Scenario _game = new();
    private PawnRef Mover => _game.Mine(Wizard);

    [Theory]
    [InlineData(2, 60)]
    [InlineData(3, 75)]
    [InlineData(4, 75)]
    public void Player_sees_the_last_round(int players, int lastRound)
    {
        var view = new GameRulesEngine(Scenario.Rulebook).GetView(new Scenario(players: players).State, 0);
        Assert.Equal((1, lastRound), (view.Round, view.LastRound));
    }

    [Fact]
    public void Match_ends_when_everyone_has_played_the_last_round()
    {
        InRound(60).At(Mover, Board.HomeSteps).PassTurn();
        Assert.Equal(TurnPhase.BeforeRoll, _game.State.Phase);
        _game.Roll(1);

        Assert.Equal((TurnPhase.Finished, 60), (_game.State.Phase, _game.State.Round));
        Assert.IsType<TurnEnded>(_game.Events[^1]);
        Assert.Equal([0, 1], _game.State.Places);
        Assert.Empty(_game.State.FinishedSeats);
        Assert.Empty(_game.Legal);
    }

    [Fact]
    public void Pawns_in_home_count_before_the_tiles_left()
    {
        // Seat 0 has less way left, but only seat 1 has a pawn in home.
        foreach (var pawn in _game.State.Seats[0].Pawns) _game.At(pawn.Pawn, 30 + pawn.Pawn.Slot);
        _game.At(_game.Theirs(Wizard), Board.HomeSteps);
        Assert.Equal([1, 0], PlacesAfterLastTurn(_game));
    }

    [Fact]
    public void Pawn_in_the_base_is_one_tile_behind_the_start_tile()
    {
        _game.At(Mover, 0);
        Assert.Equal([0, 1], PlacesAfterLastTurn(_game));
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, 0, 1)]
    public void Captures_and_then_the_later_turn_break_a_tie(int captures, int enemyCaptures, int winner)
    {
        _game.State = _game.State with { Seats = [_game.State.Seats[0] with { Captures = captures }, _game.State.Seats[1] with { Captures = enemyCaptures }] };
        Assert.Equal(winner, PlacesAfterLastTurn(_game)[0]);
    }

    [Fact]
    public void Those_who_finished_keep_their_places()
    {
        var game = new Scenario(players: 4);
        foreach (var pawn in game.State.Seats[2].Pawns) game.At(pawn.Pawn, Board.HomeSteps);
        game.At(new PawnRef(1, 0), Board.HomeSteps);
        game.State = game.State with { FinishedSeats = [2] };
        Assert.Equal([2, 1, 3, 0], PlacesAfterLastTurn(game));
    }

    [Fact]
    public void Only_captured_enemies_are_counted()
    {
        _game.OnTrack(Mover, 5).OnTrack(_game.Theirs(Wizard), 8).Roll(3).Move(Mover);
        Assert.Equal([1, 0], _game.State.Seats.Select(seat => seat.Captures));

        var game = new Scenario([Berserker]);
        var berserker = game.Mine(Berserker);
        game.OnTrack(berserker, 5).Set(game[berserker] with { Effects = [new StatusEffect(StatusEffects.Rage, 1, berserker)], AbilityUsesLeft = 0 })
            .Roll(1).Move(berserker).Roll(1).Move(berserker);
        Assert.Equal(CaptureCause.Rage, game.Single<PawnCaptured>().Cause);
        Assert.Equal([0, 0], game.State.Seats.Select(seat => seat.Captures));
    }

    [Fact]
    public void Number_left_out_of_the_file_turns_the_limit_off()
    {
        var rules = Scenario.Rulebook with { Rules = new RulesEntry(3) };
        var game = new Scenario(rules: rules);
        game.State = game.State with { Round = 500, ActiveSeat = 1 };
        game.PassTurn();

        Assert.Equal(501, game.State.Round);
        Assert.Null(new GameRulesEngine(rules).GetView(game.State, 0).LastRound);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Setting_of_the_server_turns_the_limit_off(string? turnLimit, bool hasLimit)
    {
        var rules = WithSetting(turnLimit);
        foreach (var players in new[] { 2, 4 })
            Assert.Equal(hasLimit, rules.GetView(new Scenario(players: players).State, 0).LastRound is not null);
    }

    [Fact]
    public void Setting_that_is_not_true_or_false_is_an_error() =>
        Assert.Throws<InvalidOperationException>(() => WithSetting("no"));

    private static IGameRules WithSetting(string? turnLimit) => new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["GameRules:TurnLimit"] = turnLimit,
        }).Build())
        .AddGameRules().BuildServiceProvider().GetRequiredService<IGameRules>();

    [Fact]
    public void Impossible_limit_stops_the_start() =>
        Assert.Throws<InvalidDataException>(() => RulebookTests.Changed("\"turnLimitFor2Players\":60", "\"turnLimitFor2Players\":0"));

    private Scenario InRound(int round)
    {
        _game.State = _game.State with { Round = round };
        return _game;
    }

    /// <summary>The last player of the last round passes.</summary>
    private static IReadOnlyList<int> PlacesAfterLastTurn(Scenario game)
    {
        var last = game.State.Seats.Count - 1;
        game.State = game.State with { ActiveSeat = last, Round = last == 1 ? 60 : 75 };
        // A seat with a pawn on its way has to move it, so everything is prepared for a turn without a move.
        foreach (var pawn in game.State.Seats[last].Pawns) Assert.True(pawn.Location.Zone is PawnZone.StartBase or PawnZone.Home);
        game.Roll(1);
        Assert.Equal(TurnPhase.Finished, game.State.Phase);
        return game.State.Places;
    }
}
