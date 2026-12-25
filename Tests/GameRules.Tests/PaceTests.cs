using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>What keeps a match short: double moves after 30 rounds, and the end after 60 rounds, or 75 with more than 2 players.</summary>
public sealed class PaceTests
{
    private const int FirstDoubleRound = 31;

    private readonly Scenario _game = new();
    private PawnRef Mover => _game.Mine(Wizard);

    [Theory]
    [InlineData(FirstDoubleRound - 1, 8)]
    [InlineData(FirstDoubleRound, 11)]
    public void Die_counts_twice_after_30_rounds(int round, int tile)
    {
        InRound(round).OnTrack(Mover, 5).Roll(3);
        Assert.Equal(new PawnLocation(PawnZone.Track, tile), _game.Preview(new MovePawn(Mover)).Destination);
        _game.Move(Mover).AssertOnTrack(Mover, tile);
    }

    [Theory]
    [InlineData(1, PawnZone.HomeLane)]
    [InlineData(2, PawnZone.Home)]
    [InlineData(6, PawnZone.Home)]
    public void Double_move_that_would_overshoot_home_enters_it(int roll, PawnZone zone)
    {
        InRound(FirstDoubleRound).At(Mover, Board.HomeSteps - 3).Roll(roll).Move(Mover);
        Assert.Equal(zone, _game[Mover].Location.Zone);
        Assert.Equal(Math.Min(3, 2 * roll), _game.Single<PawnMoved>().Steps);
    }

    [Fact]
    public void Leaving_the_base_still_needs_a_six_and_ends_on_the_start_tile()
    {
        InRound(FirstDoubleRound).OnTrack(_game.Mine(Trapper), 20).Roll(3);
        Assert.False(_game.Can(new MovePawn(Mover)));

        var other = new Scenario();
        other.State = other.State with { Round = FirstDoubleRound };
        other.Roll(6).Move(Mover).AssertOnTrack(Mover, 0);
    }

    [Theory]
    [InlineData(20, 7, 1)]
    // Only one of the two tiles left after the roll fits, or none.
    [InlineData(Board.HomeSteps - 6, 6, 0)]
    public void Bonus_of_an_ability_is_not_doubled(int steps, int travelled, int bonus)
    {
        var game = new Scenario([Wolf]);
        var wolf = game.Mine(Wolf);
        game.State = game.State with { Round = FirstDoubleRound };
        game.At(wolf, steps).OnTrack(game.Theirs(Wizard), Places.EnemyStart + 10).Roll(3).Move(wolf);

        Assert.Equal((travelled, bonus), (game.Single<PawnMoved>().Steps, game.Single<PawnMoved>().BonusSteps));
    }

    [Theory]
    [InlineData(2, 60)]
    [InlineData(3, 75)]
    [InlineData(4, 75)]
    public void Player_sees_when_the_pace_changes(int players, int lastRound)
    {
        var view = new GameRulesEngine(Scenario.Rulebook).GetView(new Scenario(players: players).State, 0);
        Assert.Equal((1, FirstDoubleRound, lastRound), (view.Round, view.DoubleMovesFromRound, view.LastRound));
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
        foreach (var pawn in _game.State.Seats[0].Pawns) _game.At(pawn.Pawn, 40 + pawn.Pawn.Slot);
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
    public void Numbers_left_out_of_the_file_turn_the_rules_off()
    {
        var rules = Scenario.Rulebook with { Rules = new RulesEntry(3) };
        var game = new Scenario(rules: rules);
        game.State = game.State with { Round = 500, ActiveSeat = 1 };
        game.PassTurn();

        Assert.Equal(501, game.State.Round);
        var view = new GameRulesEngine(rules).GetView(game.State, 0);
        Assert.Equal((null, null), (view.DoubleMovesFromRound, view.LastRound));
    }

    [Theory]
    [InlineData(null, null, true, true)]
    [InlineData("true", "true", true, true)]
    [InlineData("false", null, false, true)]
    [InlineData(null, "false", true, false)]
    [InlineData("false", "false", false, false)]
    public void Settings_of_the_server_turn_each_rule_off(string? doubleMoves, string? turnLimit, bool hasDoubleMoves, bool hasLimit)
    {
        var rules = WithSettings(doubleMoves, turnLimit);
        foreach (var players in new[] { 2, 4 })
        {
            var view = rules.GetView(new Scenario(players: players).State, 0);
            Assert.Equal((hasDoubleMoves, hasLimit), (view.DoubleMovesFromRound is not null, view.LastRound is not null));
        }
    }

    [Fact]
    public void Setting_that_is_not_true_or_false_is_an_error() =>
        Assert.Throws<InvalidOperationException>(() => WithSettings("no", null));

    private static IGameRules WithSettings(string? doubleMoves, string? turnLimit) => new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["GameRules:DoubleMoves"] = doubleMoves,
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
