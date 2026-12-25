using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

using Abilities = Runepawn.Contracts.Common.Abilities;

public sealed class EternalFlameTests
{
    private readonly Scenario _game = new([Inferno], [Jester]);
    private PawnRef Fire => _game.Mine(Inferno);
    private PawnRef Enemy => _game.Theirs(Wizard);
    private PawnRef Other => _game.Theirs(Poisoner);

    /// <summary>Seat 0 moves a pawn far from the fire, then seat 1 moves <paramref name="mover"/>.</summary>
    private void Round(PawnRef mover)
    {
        _game.Roll(1).Move(_game.Mine(Trapper));
        _game.Roll(1).Move(mover);
        if (_game.State.ActiveSeat == 1) _game.Do(new EndTurn());
    }

    private int? BurnTurns(PawnRef pawn) => _game[pawn].Effects.SingleOrDefault(e => e.Id == StatusEffects.Burning)?.TurnsLeft;

    public EternalFlameTests() =>
        _game.OnTrack(_game.Mine(Trapper), 2).Set(_game[_game.Mine(Trapper)] with { AbilityUsesLeft = 0 });

    [Fact]
    public void Captures_after_three_turns_without_a_move_and_grows()
    {
        _game.OnTrack(Fire, 40).OnTrack(Enemy, 42).At(Other, 0);
        Round(Other);
        Assert.Equal(2, BurnTurns(Enemy));
        Round(Other);
        Assert.Equal(1, BurnTurns(Enemy));
        Round(Other);

        _game.AssertInBase(Enemy);
        Assert.Equal((CaptureCause.Fire, Fire), (_game.Single<PawnCaptured>().Cause, _game.Single<PawnCaptured>().CapturedBy));
        Assert.Equal(new StacksChanged(Fire, 1), _game.Single<StacksChanged>());
        Assert.Equal(1, _game[Fire].Stacks);
    }

    [Theory]
    [InlineData(37, 0, false)]
    [InlineData(38, 0, true)]
    [InlineData(42, 0, true)]
    [InlineData(43, 0, false)]
    [InlineData(43, 1, true)]
    [InlineData(37, 1, true)]
    public void Reaches_two_tiles_both_ways_and_one_more_for_each_stack(int tile, int stacks, bool burns)
    {
        _game.OnTrack(Fire, 40).Set(_game[Fire] with { Stacks = stacks }).OnTrack(Enemy, tile).Roll(1).Move(_game.Mine(Trapper));
        Assert.Equal(burns ? 3 : null, BurnTurns(Enemy));
    }

    [Fact]
    public void Moving_within_the_fire_starts_the_count_again()
    {
        _game.OnTrack(Fire, 40).OnTrack(Enemy, 38);
        Round(Enemy);
        Assert.Equal(EffectRemovalReason.Escaped, _game.Events.OfType<EffectRemoved>().Single().Reason);
        Assert.Null(BurnTurns(Enemy));

        _game.Roll(1).Move(_game.Mine(Trapper));
        Assert.Equal(3, BurnTurns(Enemy));
    }

    [Fact]
    public void Burning_ends_when_the_fire_moves_away()
    {
        _game.OnTrack(Fire, 40).OnTrack(Enemy, 38).At(Other, 0);
        Round(Other);
        _game.Roll(6).Move(Fire);
        Assert.Null(BurnTurns(Enemy));
        Assert.Single(_game.Events.OfType<EffectRemoved>());
    }

    [Fact]
    public void Capturing_the_inferno_ends_the_fire_and_its_stacks()
    {
        _game.OnTrack(Fire, 40).Set(_game[Fire] with { Stacks = 2 }).OnTrack(Enemy, 38).OnTrack(Other, 39);
        _game.Roll(1).Move(_game.Mine(Trapper)).Roll(1).Move(Other);

        _game.AssertInBase(Fire);
        Assert.Equal(0, _game[Fire].Stacks);
        Assert.Null(BurnTurns(Enemy));
    }

    [Fact]
    public void Does_not_burn_the_jester_or_allies()
    {
        var jester = _game.Theirs(Jester);
        _game.OnTrack(Fire, 40).OnTrack(jester, 41).OnTrack(_game.Mine(Wizard), 39).Roll(1).Move(_game.Mine(Trapper));
        Assert.Null(BurnTurns(jester));
        _game.Roll(1).Move(jester);
        Assert.Null(BurnTurns(_game.Mine(Wizard)));
    }
}

public sealed class SoulHarvestTests
{
    private readonly Scenario _game = new([SoulCollector]);
    private PawnRef Collector => _game.Mine(SoulCollector);
    private PawnRef Ally => _game.Mine(Wizard);
    private PawnRef Enemy => _game.Theirs(Wizard);

    private Scenario WithSouls(int souls) => _game.Set(_game[Collector] with { Stacks = souls });

    [Fact]
    public void Collects_a_soul_for_any_captured_pawn_up_to_the_limit()
    {
        _game.OnTrack(Collector, 40).OnTrack(Ally, 5).OnTrack(Enemy, 8).Roll(3).Move(Ally);
        Assert.Equal(1, _game[Collector].Stacks);

        // Also for the player's own pawn.
        var other = _game.Theirs(Poisoner);
        _game.OnTrack(other, 6).Roll(2).Move(other);
        _game.AssertInBase(Ally);
        Assert.Equal(2, _game[Collector].Stacks);
    }

    [Fact]
    public void Does_not_collect_above_the_limit_but_does_on_the_home_lane()
    {
        _game.OnTrack(Collector, 40).OnTrack(Ally, 5).OnTrack(Enemy, 8);
        WithSouls(3).Roll(3).Move(Ally);
        Assert.Equal(3, _game[Collector].Stacks);

        var other = new Scenario([SoulCollector]);
        other.At(other.Mine(SoulCollector), Places.FirstLaneStep).OnTrack(other.Mine(Wizard), 5).OnTrack(other.Theirs(Wizard), 8);
        other.Roll(3).Move(other.Mine(Wizard));
        Assert.Equal(1, other[other.Mine(SoulCollector)].Stacks);
    }

    [Fact]
    public void Full_collection_gives_one_extra_roll_only_for_the_collector()
    {
        _game.OnTrack(Collector, 10).OnTrack(Ally, 20);
        WithSouls(3).Roll(2).Move(Collector);

        Assert.Equal(new ExtraRollGranted(0, Collector), _game.Single<ExtraRollGranted>());
        Assert.Equal((0, TurnPhase.BeforeRoll), (_game.State.ActiveSeat, _game.State.Phase));
        Assert.Equal([new RollDice()], _game.Legal.Select(l => l.Action));

        _game.Roll(6);
        Assert.Equal([new MovePawn(Collector)], _game.Legal.Select(l => l.Action));
        _game.Move(Collector);

        _game.AssertOnTrack(Collector, 18);
        Assert.Empty(_game.Events.OfType<ExtraRollGranted>());
        Assert.Equal(1, _game.State.ActiveSeat);
        Assert.Equal(3, _game[Collector].Stacks);
        Assert.Null(_game.State.RollOnlyFor);
    }

    [Fact]
    public void The_capture_that_completes_the_collection_counts_at_once()
    {
        _game.OnTrack(Collector, 10).OnTrack(Enemy, 12);
        WithSouls(2).Roll(2).Move(Collector);
        Assert.Equal(Collector, _game.State.RollOnlyFor);
    }

    [Fact]
    public void Moves_of_other_pawns_and_a_missing_soul_give_nothing()
    {
        _game.OnTrack(Collector, 10).OnTrack(Ally, 20);
        Assert.Equal(1, WithSouls(3).Roll(2).Move(Ally).State.ActiveSeat);

        _game.TurnOf(0);
        Assert.Equal(1, WithSouls(2).Roll(2).Move(Collector).State.ActiveSeat);
    }

    [Fact]
    public void Extra_roll_that_the_collector_cannot_use_passes_the_turn()
    {
        _game.At(Collector, Places.LastTrackStep - 2).At(_game.Mine(Poisoner), Places.LastTrackStep + 2).OnTrack(Ally, 20);
        WithSouls(3).Roll(1).Move(Collector).Roll(3);
        Assert.Equal(1, _game.State.ActiveSeat);
    }

    [Fact]
    public void Capture_takes_the_souls()
    {
        _game.OnTrack(Collector, 32).OnTrack(Enemy, 30);
        WithSouls(3).TurnOf(1).Roll(2).Move(Enemy);
        Assert.Equal(0, _game[Collector].Stacks);
    }
}

public sealed class ChargeTests
{
    private readonly Scenario _game = new([Chivalry], [Jester]);
    private PawnRef Rider => _game.Mine(Chivalry);
    private PawnRef Enemy => _game.Theirs(Wizard);
    private UseAbility Charge => new(Rider, null);

    [Fact]
    public void Captures_the_first_enemy_and_stops_there()
    {
        _game.OnTrack(Rider, 11).OnTrack(Enemy, 14).OnTrack(_game.Theirs(Poisoner), 15);
        var preview = _game.Preview(Charge);
        Assert.Equal(new PawnLocation(PawnZone.Track, 14), preview.Destination);
        Assert.Equal([Enemy], preview.Captures);

        _game.Do(Charge);
        _game.AssertOnTrack(Rider, 14);
        _game.AssertInBase(Enemy);
        Assert.Equal(CaptureCause.Charge, _game.Single<PawnCaptured>().Cause);
        Assert.Empty(_game[Rider].Effects);
        Assert.Equal((1, 0), (_game.State.ActiveSeat, _game[Rider].AbilityUsesLeft));
    }

    [Fact]
    public void Stops_stunned_at_the_corner_for_one_turn()
    {
        _game.OnTrack(Rider, 11).Do(Charge);
        _game.AssertOnTrack(Rider, 16);
        Assert.Equal(1, Assert.Single(_game[Rider].Effects).TurnsLeft);

        _game.Set(_game[Rider] with { AbilityUsesLeft = 1 }).PassTurn();
        Assert.False(_game.Can(Charge));
        // Nothing else can move, so the turn passes.
        _game.Roll(3);
        Assert.Equal((1, 0), (_game.State.ActiveSeat, _game[Rider].Effects.Count));

        _game.PassTurn();
        Assert.True(_game.Can(Charge));
        Assert.True(_game.Roll(3).Can(new MovePawn(Rider)));
    }

    [Theory]
    [InlineData(9, 11)]
    [InlineData(4, 9)]
    [InlineData(3, 4)]
    [InlineData(45, 46)]
    public void Runs_to_the_next_corner_or_to_the_turn_into_the_home_lane(int from, int to) =>
        Assert.Equal(new PawnLocation(PawnZone.Track, to), _game.OnTrack(Rider, from).Preview(Charge).Destination);

    [Theory]
    [InlineData(true, 14)]
    [InlineData(false, 14)]
    [InlineData(true, 16)]
    [InlineData(false, 16)]
    public void Stops_before_a_pawn_that_it_cannot_capture_without_a_stun(bool own, int tile)
    {
        var obstacle = own ? _game.Mine(Wizard) : _game.Theirs(Jester);
        _game.OnTrack(Rider, 11).OnTrack(obstacle, tile).OnTrack(Enemy, 17);
        Assert.Empty(_game.Preview(Charge).Captures);

        _game.Do(Charge);
        _game.AssertOnTrack(Rider, tile - 1);
        _game.AssertOnTrack(obstacle, tile);
        Assert.Empty(_game[Rider].Effects);
        Assert.Equal((1, 0), (_game.State.ActiveSeat, _game[Rider].AbilityUsesLeft));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Needs_room_before_a_pawn_that_it_cannot_capture(bool own) =>
        Assert.False(_game.OnTrack(Rider, 11).OnTrack(own ? _game.Mine(Wizard) : _game.Theirs(Jester), 12).Can(Charge));

    [Fact]
    public void Captures_on_a_start_tile()
    {
        _game.OnTrack(Rider, 23).OnTrack(Enemy, Places.EnemyStart).Do(Charge);
        _game.AssertOnTrack(Rider, Places.EnemyStart);
        _game.AssertInBase(Enemy);
    }

    [Theory]
    [InlineData(Places.LastTrackStep)]
    [InlineData(Places.FirstLaneStep)]
    public void Needs_track_ahead(int steps) => Assert.False(_game.At(Rider, steps).Can(Charge));

    [Fact]
    public void Trap_at_the_end_captures_the_rider_and_protects_the_enemy()
    {
        var trapper = _game.Theirs(Trapper);
        _game.OnTrack(Rider, 11).OnTrack(trapper, 14).WithTrap(trapper, 14);
        Assert.Empty(_game.Preview(Charge).Captures);

        _game.Do(Charge);
        _game.AssertInBase(Rider);
        _game.AssertOnTrack(trapper, 14);
        Assert.Empty(_game[Rider].Effects);
    }

    [Fact]
    public void Traps_on_the_way_are_jumped_over()
    {
        var trapper = _game.Theirs(Trapper);
        _game.OnTrack(Rider, 11).OnTrack(trapper, 40).WithTrap(trapper, 13).Do(Charge);
        _game.AssertOnTrack(Rider, 16);
    }
}

public sealed class StarvationTests
{
    private static Scenario Game(string? captures = null) => new([Famine], [Jester, Wizard, Poisoner, Trapper], captures is null
        ? null : RulebookTests.Changed("\"captures\":\"half\"", $"\"captures\":{captures}"));

    private static Scenario EnterHome(Scenario game) =>
        game.At(game.Mine(Famine), Board.HomeSteps - 1).Roll(1).Move(game.Mine(Famine));

    [Theory]
    [InlineData(null, 2)]
    [InlineData("1", 1)]
    [InlineData("5", 3)]
    [InlineData("\"all\"", 3)]
    public void Entering_home_captures_the_most_advanced_enemies(string? captures, int expected)
    {
        var game = Game(captures);
        var (first, second, third) = (game.Theirs(Wizard), game.Theirs(Poisoner), game.Theirs(Trapper));
        EnterHome(game.At(third, 10).At(first, 40).At(second, 20).At(game.Theirs(Jester), 50));

        Assert.Equal(new[] { first, second, third }.Take(expected), game.Events.OfType<PawnCaptured>().Select(e => e.Pawn));
        Assert.All(game.Events.OfType<PawnCaptured>(), e => Assert.Equal(CaptureCause.Starvation, e.Cause));
        Assert.Equal(Abilities.Starvation, game.Single<AbilityUsed>().Ability);
    }

    [Fact]
    public void Pawns_on_the_home_lane_and_the_jester_are_safe()
    {
        var game = Game("\"all\"");
        EnterHome(game.At(game.Theirs(Wizard), Places.FirstLaneStep).At(game.Theirs(Jester), 20));
        Assert.Empty(game.Events.OfType<PawnCaptured>());
        Assert.Empty(game.Events.OfType<AbilityUsed>());
    }

    [Fact]
    public void Captures_on_a_start_tile_too()
    {
        var game = Game();
        EnterHome(game.At(game.Theirs(Wizard), 0));
        game.AssertInBase(game.Theirs(Wizard));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("\"most\"")]
    [InlineData("1.5")]
    public void Wrong_amount_stops_the_start(string captures) => Assert.Throws<InvalidDataException>(() => Game(captures));
}

public sealed class CallOfTheSeaTests
{
    private readonly Scenario _game = new([Siren], [Jester]);
    private PawnRef MySiren => _game.Mine(Siren);
    private PawnRef Enemy => _game.Theirs(Wizard);

    /// <summary>Seat 1 ends its turn without moving anything.</summary>
    private void StartMyTurn()
    {
        _game.State = _game.State with { ActiveSeat = 1, Phase = TurnPhase.AfterMove };
        _game.Do(new EndTurn());
    }

    [Fact]
    public void Enemy_has_a_whole_turn_to_get_away()
    {
        _game.OnTrack(MySiren, 38).OnTrack(Enemy, 41).Roll(2).Move(MySiren);
        _game.AssertOnTrack(Enemy, 41);
        Assert.Equal(1, _game.State.ActiveSeat);

        _game.Roll(6).Move(Enemy);
        Assert.Equal(0, _game.State.ActiveSeat);
        _game.AssertOnTrack(Enemy, 47);
    }

    [Fact]
    public void Enemy_that_stays_is_captured_at_the_start_of_her_turn()
    {
        var other = _game.Theirs(Poisoner);
        _game.OnTrack(MySiren, 38).OnTrack(Enemy, 41).OnTrack(other, 5).Set(_game[other] with { AbilityUsesLeft = 0 }).Roll(2).Move(MySiren);
        _game.Roll(1).Move(other);
        if (_game.State.ActiveSeat == 1) _game.Do(new EndTurn());
        _game.AssertInBase(Enemy);
    }

    [Theory]
    [InlineData(35, 36)]
    [InlineData(45, 44)]
    [InlineData(34, 34)]
    [InlineData(46, 46)]
    public void Pulls_enemies_within_five_tiles_by_one_tile(int from, int to)
    {
        _game.OnTrack(MySiren, 40).OnTrack(Enemy, from);
        StartMyTurn();
        _game.AssertOnTrack(Enemy, to);
        Assert.Equal((0, TurnPhase.BeforeRoll), (_game.State.ActiveSeat, _game.State.Phase));
        Assert.Equal(from == to ? 0 : 1, _game.Events.OfType<AbilityUsed>().Count());
    }

    [Theory]
    [InlineData(39)]
    [InlineData(41)]
    public void Captures_a_pawn_that_reaches_her(int tile)
    {
        _game.OnTrack(MySiren, 40).OnTrack(Enemy, tile);
        StartMyTurn();
        _game.AssertInBase(Enemy);
        Assert.Equal(new PawnCaptured(Enemy, new(PawnZone.Track, tile), MySiren, CaptureCause.Siren), _game.Single<PawnCaptured>());
    }

    [Fact]
    public void Nearer_pawns_make_room_and_an_obstacle_stops()
    {
        var (near, blocked) = (_game.Theirs(Poisoner), _game.Theirs(Trapper));
        _game.OnTrack(MySiren, 40).OnTrack(near, 38).OnTrack(Enemy, 37).OnTrack(_game.Mine(Poisoner), 42).OnTrack(blocked, 43);
        StartMyTurn();

        _game.AssertOnTrack(near, 39);
        _game.AssertOnTrack(Enemy, 38);
        _game.AssertOnTrack(blocked, 43);
    }

    [Fact]
    public void Pulls_from_a_start_tile_but_not_the_jester()
    {
        var jester = _game.Theirs(Jester);
        _game.OnTrack(MySiren, 27).OnTrack(jester, 29).OnTrack(Enemy, Places.EnemyStart);
        StartMyTurn();
        _game.AssertOnTrack(jester, 29);
        _game.AssertOnTrack(Enemy, Places.EnemyStart + 1);
    }

    [Fact]
    public void Does_not_pull_past_the_turn_into_the_home_lane()
    {
        // The last track tile of seat 1 is 22. The Siren stands behind it on the way around the board.
        _game.OnTrack(MySiren, 25).At(Enemy, Places.LastTrackStep);
        StartMyTurn();
        Assert.Equal(Places.LastTrackStep, _game[Enemy].Steps);
    }

    [Fact]
    public void Pulled_pawn_falls_into_a_trap()
    {
        var trapper = _game.Mine(Trapper);
        _game.OnTrack(MySiren, 40).OnTrack(trapper, 20).WithTrap(trapper, 37).OnTrack(Enemy, 36);
        StartMyTurn();
        _game.AssertInBase(Enemy);
        Assert.Equal(CaptureCause.Trap, _game.Single<PawnCaptured>().Cause);
    }
}
