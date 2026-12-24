using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

public sealed class MovementTests
{
    private readonly Scenario _game = new();
    private PawnRef Mover => _game.Mine(Wizard);

    [Theory]
    [InlineData(0, 0, PawnZone.Track, 0)]
    [InlineData(0, Places.LastTrackStep, PawnZone.Track, Places.LastTrackStep)]
    [InlineData(1, 0, PawnZone.Track, Places.EnemyStart)]
    [InlineData(1, Places.EnemyStart, PawnZone.Track, 0)]
    [InlineData(1, Places.LastTrackStep, PawnZone.Track, Places.EnemyStart - 2)]
    [InlineData(1, Places.FirstLaneStep, PawnZone.HomeLane, 0)]
    [InlineData(0, Board.HomeSteps - 1, PawnZone.HomeLane, Board.HomeLaneLength - 1)]
    [InlineData(0, Board.HomeSteps, PawnZone.Home, 0)]
    public void Steps_match_the_board(int seat, int steps, PawnZone zone, int index) =>
        Assert.Equal(new PawnLocation(zone, index), Track.Locate(2, seat, steps));

    [Fact]
    public void Players_start_on_opposite_sides() => Assert.Equal([0, Places.EnemyStart], Board.StartTiles[2]);

    [Fact]
    public void Move_enters_the_home_lane()
    {
        _game.At(Mover, Places.LastTrackStep - 1).Roll(4).Move(Mover);
        Assert.Equal(new PawnMoved(Mover, new(PawnZone.Track, Places.LastTrackStep - 1), new(PawnZone.HomeLane, 2), 4, 0), _game.Events[0]);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void Home_needs_an_exact_roll(int roll, bool reachesHome)
    {
        _game.At(Mover, Board.HomeSteps - 3).At(_game.Mine(Trapper), 0).Roll(roll);
        Assert.Equal(roll <= 3, _game.Can(new MovePawn(Mover)));
        if (roll > 3) return;

        _game.Move(Mover);
        Assert.Equal(reachesHome, _game.Events.OfType<PawnReachedHome>().Any());
        Assert.Equal(reachesHome ? PawnZone.Home : PawnZone.HomeLane, _game[Mover].Location.Zone);
    }

    [Fact]
    public void Pawn_in_home_does_not_move()
    {
        _game.At(Mover, Board.HomeSteps).OnTrack(_game.Mine(Trapper), 5).Roll(6);
        Assert.False(_game.Can(new MovePawn(Mover)));
    }

    [Fact]
    public void Four_pawns_home_win()
    {
        foreach (var pawn in _game.State.Seats[0].Pawns) _game.At(pawn.Pawn, Board.HomeSteps);
        _game.At(Mover, Board.HomeSteps - 1).Roll(1).Move(Mover);

        Assert.Equal(new PlayerFinished(0, 1), _game.Events[^1]);
        Assert.Equal((TurnPhase.Finished, 0), (_game.State.Phase, Assert.Single(_game.State.FinishedSeats)));
        Assert.Empty(_game.Legal);
        Assert.Equal(ErrorCode.IllegalAction, new GameRulesEngine(Scenario.Rulebook).Apply(_game.State, 0, new RollDice(), 1, _ => 0).Error?.Code);
    }

    [Fact]
    public void Move_captures_the_enemy_on_the_tile()
    {
        var enemy = _game.Theirs(Wizard);
        _game.OnTrack(Mover, 5).OnTrack(enemy, 8).Roll(3);

        var preview = _game.Preview(new MovePawn(Mover));
        Assert.Equal(new PawnLocation(PawnZone.Track, 8), preview.Destination);
        Assert.Equal([enemy], preview.Captures);

        _game.Move(Mover);
        _game.AssertInBase(enemy);
        _game.AssertOnTrack(Mover, 8);
        Assert.Contains(new PawnCaptured(enemy, new(PawnZone.Track, 8), Mover, CaptureCause.Move), _game.Events);
    }

    [Fact]
    public void Jumping_over_a_pawn_does_not_capture()
    {
        var enemy = _game.Theirs(Wizard);
        _game.OnTrack(Mover, 5).OnTrack(enemy, 7).Roll(3).Move(Mover);
        _game.AssertOnTrack(enemy, 7);
    }

    [Fact]
    public void Own_pawn_blocks_its_tile_but_can_be_jumped_over()
    {
        var ally = _game.Mine(Trapper);
        _game.OnTrack(Mover, 5).OnTrack(ally, 8).Roll(3);
        Assert.Equal([new MovePawn(ally)], _game.Legal.Select(l => l.Action));

        var other = new Scenario();
        other.OnTrack(Mover, 5).OnTrack(ally, 8).Roll(4).Move(Mover).AssertOnTrack(Mover, 9);
    }

    [Fact]
    public void Own_pawn_blocks_its_home_lane_tile_but_not_home()
    {
        var ally = _game.Mine(Trapper);
        _game.At(Mover, Places.LastTrackStep).At(ally, Places.LastTrackStep + 3).Roll(3);
        Assert.False(_game.Can(new MovePawn(Mover)));

        var other = new Scenario();
        other.At(Mover, Places.LastTrackStep).At(ally, Board.HomeSteps).Roll(Board.HomeLaneLength + 1).Move(Mover);
        Assert.Equal(PawnZone.Home, other[Mover].Location.Zone);
    }

    [Fact]
    public void Own_pawn_on_the_start_tile_blocks_leaving_the_base()
    {
        _game.OnTrack(Mover, 0).Roll(6);
        Assert.Equal([new MovePawn(Mover)], _game.Legal.Select(l => l.Action));
    }

    [Fact]
    public void Turn_passes_when_every_pawn_is_blocked()
    {
        // The Jester captures nobody.
        var game = new Scenario([Jester]);
        game.OnTrack(game.Mine(Jester), 10).OnTrack(game.Theirs(Wizard), 12).Roll(2);
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Places.EnemyStart)]
    public void Start_tile_protects_nobody(int tile)
    {
        // Seat 1 reaches tile 0 on its way, seat 0 reaches the start tile of seat 1.
        var mover = tile == 0 ? _game.Theirs(Wizard) : Mover;
        var other = tile == 0 ? _game.Mine(Trapper) : _game.Theirs(Trapper);
        _game.TurnOf(mover.Seat).OnTrack(other, tile).OnTrack(mover, tile == 0 ? Board.TrackLength - 2 : Places.EnemyStart - 2).Roll(2);

        _game.Move(mover).AssertInBase(other);
        _game.AssertOnTrack(mover, tile);
    }

    [Fact]
    public void Pawn_leaving_the_base_captures_on_its_start_tile()
    {
        var enemy = _game.Theirs(Wizard);
        _game.OnTrack(enemy, 0).Roll(6).Move(Mover);

        _game.AssertInBase(enemy);
        Assert.Equal(TurnPhase.BeforeRoll, _game.State.Phase);
    }

    [Fact]
    public void Captured_pawn_loses_effects_and_regains_uses()
    {
        var enemy = _game.Theirs(Wizard);
        _game.OnTrack(Mover, 5).OnTrack(enemy, 8).WithPoison(enemy, _game.Mine(Poisoner));
        _game.Set(_game[enemy] with { AbilityUsesLeft = 1 }).Roll(3).Move(Mover);

        Assert.Empty(_game[enemy].Effects);
        Assert.Equal(2, _game[enemy].AbilityUsesLeft);
        Assert.Equal(EffectRemovalReason.Captured, _game.Single<EffectRemoved>().Reason);
    }
}
