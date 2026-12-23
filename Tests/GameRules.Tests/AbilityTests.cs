using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

using Abilities = Runepawn.Contracts.Common.Abilities;

public sealed class ScentTests
{
    private readonly Scenario _game = new([Wolf]);
    private PawnRef MyWolf => _game.Mine(Wolf);
    private int Bonus(int roll = 2) => _game.Roll(roll).Move(MyWolf).Single<PawnMoved>().BonusSteps;

    [Fact]
    public void Enemy_anywhere_ahead_gives_one_step()
    {
        _game.OnTrack(MyWolf, 5).OnTrack(_game.Theirs(Wizard), 45).Roll(2);
        Assert.Equal(new PawnLocation(PawnZone.Track, 8), _game.Preview(new MovePawn(MyWolf)).Destination);

        _game.Move(MyWolf);
        _game.AssertOnTrack(MyWolf, 8);
        var moved = _game.Single<PawnMoved>();
        Assert.Equal((3, 1), (moved.Steps, moved.BonusSteps));
    }

    [Fact]
    public void Nearer_ally_hides_the_enemy()
    {
        _game.OnTrack(MyWolf, 5).OnTrack(_game.Mine(Wizard), 9).OnTrack(_game.Theirs(Wizard), 12);
        Assert.Equal(0, Bonus());
    }

    [Fact]
    public void Wolf_sees_past_the_turn_to_its_home_lane()
    {
        _game.OnTrack(MyWolf, Places.LastTrackStep - 2).OnTrack(_game.Theirs(Wizard), 3);
        Assert.Equal(1, Bonus());
    }

    [Fact]
    public void Empty_track_gives_nothing()
    {
        _game.OnTrack(MyWolf, 5);
        Assert.Equal(0, Bonus());
    }

    [Fact]
    public void Works_only_on_the_track()
    {
        _game.At(MyWolf, Places.FirstLaneStep).OnTrack(_game.Theirs(Wizard), 30);
        Assert.Equal(0, Bonus());
    }

    [Fact]
    public void Works_right_after_leaving_the_base()
    {
        _game.OnTrack(_game.Theirs(Wizard), 30).Roll(6).Move(MyWolf);
        Assert.Equal(1, Bonus());
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Wolf_cannot_move_when_the_bonus_would_overshoot_home(int roll, bool allowed)
    {
        _game.At(MyWolf, Places.LastTrackStep).At(_game.Mine(Wizard), Places.FirstLaneStep).OnTrack(_game.Theirs(Wizard), 30).Roll(roll);
        Assert.Equal(allowed, _game.Can(new MovePawn(MyWolf)));
    }
}

public sealed class FoolsImmunityTests
{
    private readonly Scenario _game = new([Jester], [Jester]);

    [Fact]
    public void Cannot_end_a_move_on_an_enemy()
    {
        var jester = _game.Mine(Jester);
        _game.OnTrack(jester, 5).OnTrack(_game.Theirs(Wizard), 8).At(_game.Mine(Wizard), Places.FirstLaneStep).Roll(3);
        Assert.Equal([new MovePawn(_game.Mine(Wizard))], _game.Legal.Select(l => l.Action));
    }

    [Fact]
    public void Enemy_on_the_start_tile_keeps_it_in_the_base()
    {
        _game.OnTrack(_game.Theirs(Wizard), 0).Roll(6);
        Assert.False(_game.Can(new MovePawn(_game.Mine(Jester))));
        Assert.True(_game.Can(new MovePawn(_game.Mine(Wizard))));
    }

    [Fact]
    public void Can_be_captured()
    {
        var (wizard, jester) = (_game.Mine(Wizard), _game.Theirs(Jester));
        _game.OnTrack(wizard, 5).OnTrack(jester, 8).Roll(3).Move(wizard);
        _game.AssertInBase(jester);
    }

    [Fact]
    public void Enemy_trap_stays_hidden_under_the_jester()
    {
        var (jester, trapper) = (_game.Mine(Jester), _game.Theirs(Trapper));
        _game.OnTrack(trapper, 40).WithTrap(trapper, 8).OnTrack(jester, 5).Roll(3).Move(jester);

        _game.AssertOnTrack(jester, 8);
        Assert.Single(_game.State.Traps);
        Assert.Equal([typeof(PawnMoved), typeof(TurnEnded), typeof(TurnStarted)], _game.Events.Select(e => e.GetType()));
    }

    [Fact]
    public void Cannot_be_poisoned()
    {
        var poisoner = _game.Mine(Poisoner);
        _game.OnTrack(poisoner, 5).OnTrack(_game.Theirs(Jester), 40);
        Assert.False(_game.Can(new UseAbility(poisoner, _game.Theirs(Jester))));
    }
}

public sealed class TeleportTests
{
    private readonly Scenario _game = new([Jester]);
    private PawnRef MyWizard => _game.Mine(Wizard);
    private PawnRef Ally => _game.Mine(Poisoner);

    [Fact]
    public void Swaps_two_pawns_and_ends_the_turn()
    {
        _game.OnTrack(MyWizard, 5).OnTrack(Ally, 40);
        Assert.Equal(new PawnLocation(PawnZone.Track, 40), _game.Preview(new UseAbility(MyWizard, Ally)).Destination);

        _game.Use(MyWizard, Ally);
        _game.AssertOnTrack(MyWizard, 40);
        _game.AssertOnTrack(Ally, 5);
        Assert.Equal((40, 5, 1), (_game[MyWizard].Steps, _game[Ally].Steps, _game[MyWizard].AbilityUsesLeft));
        Assert.Equal(1, _game.State.ActiveSeat);
        Assert.Equal([typeof(AbilityUsed), typeof(PawnsSwapped), typeof(TurnEnded), typeof(TurnStarted)], _game.Events.Select(e => e.GetType()));
    }

    [Theory]
    [InlineData(Places.FirstLaneStep)]
    [InlineData(Board.HomeSteps)]
    public void Both_pawns_must_be_on_the_track(int steps)
    {
        Assert.False(_game.OnTrack(MyWizard, 5).At(Ally, steps).Can(new UseAbility(MyWizard, Ally)));
        Assert.False(_game.At(MyWizard, Places.FirstLaneStep).OnTrack(Ally, 5).Can(new UseAbility(MyWizard, Ally)));
    }

    [Fact]
    public void Cannot_target_an_enemy_or_a_pawn_in_base()
    {
        _game.OnTrack(MyWizard, 5).OnTrack(_game.Theirs(Wizard), 9);
        Assert.Equal([new RollDice()], _game.Legal.Select(l => l.Action));
    }

    [Fact]
    public void Is_not_available_after_a_roll_or_without_uses()
    {
        _game.OnTrack(MyWizard, 5).OnTrack(Ally, 40);
        var use = new UseAbility(MyWizard, Ally);
        Assert.False(_game.Set(_game[MyWizard] with { AbilityUsesLeft = 0 }).Can(use));
        _game.Set(_game[MyWizard] with { AbilityUsesLeft = 2 }).OnTrack(_game.Theirs(Wizard), 30).Roll(1);
        Assert.False(_game.Can(use));
        Assert.False(_game.Move(Ally).Can(use));
        Assert.Equal(TurnPhase.AfterMove, _game.State.Phase);
    }

    [Fact]
    public void Wizard_falls_into_a_trap_hidden_under_the_jester()
    {
        var (jester, trapper) = (_game.Mine(Jester), _game.Theirs(Trapper));
        _game.OnTrack(trapper, 45).WithTrap(trapper, 40).OnTrack(MyWizard, 5).OnTrack(jester, 40).Use(MyWizard, jester);

        _game.AssertInBase(MyWizard);
        _game.AssertOnTrack(jester, 5);
        Assert.Equal(3, _game[trapper].AbilityUsesLeft);
    }
}

public sealed class ToxicShotTests
{
    private readonly Scenario _game = new();
    private PawnRef Shooter => _game.Mine(Poisoner);
    private PawnRef Victim => _game.Theirs(Wizard);

    [Fact]
    public void Poisons_an_enemy_without_ending_the_turn()
    {
        _game.OnTrack(Shooter, 5).OnTrack(Victim, 45).Use(Shooter, Victim);

        var poison = new StatusEffect(StatusEffects.Poison, 6, Shooter);
        Assert.Equal([new AbilityUsed(Shooter, Abilities.ToxicShot, Victim), new EffectApplied(Victim, poison)], _game.Events);
        Assert.Equal([poison], _game[Victim].Effects);
        Assert.Equal((0, TurnPhase.BeforeRoll), (_game.State.ActiveSeat, _game.State.Phase));
        Assert.Equal(0, _game[Shooter].AbilityUsesLeft);
    }

    [Fact]
    public void Target_must_be_on_the_track_and_not_poisoned()
    {
        var other = _game.Theirs(Trapper);
        _game.OnTrack(Shooter, 5).At(Victim, Places.FirstLaneStep + 1).OnTrack(other, 40).WithPoison(other, Shooter);
        Assert.Equal([new RollDice()], _game.Legal.Select(l => l.Action));
    }

    [Fact]
    public void Captures_after_six_turns_of_the_victims_owner()
    {
        _game.OnTrack(Shooter, 5).OnTrack(Victim, 30).Use(Shooter, Victim).Roll(1).Move(Shooter);
        for (var turn = 1; turn <= 6; turn++)
        {
            Assert.Equal(PawnZone.Track, _game[Victim].Location.Zone);
            _game.Roll(1).Move(Victim);
            Assert.Equal(6 - turn, _game.Single<EffectTicked>().TurnsLeft);
            if (turn < 6) _game.Roll(1).Move(Shooter);
        }

        _game.AssertInBase(Victim);
        Assert.Equal(new PawnCaptured(Victim, new(PawnZone.Track, 36), Shooter, CaptureCause.Poison), _game.Single<PawnCaptured>());
        Assert.Equal(EffectRemovalReason.Expired, _game.Single<EffectRemoved>().Reason);
    }

    [Fact]
    public void Six_can_cure_instead_of_moving()
    {
        _game.TurnOf(1).OnTrack(Victim, 30).WithPoison(Victim, Shooter, 1).Roll(6);
        Assert.True(_game.Can(new MovePawn(Victim)));
        _game.Do(new CurePawn(Victim));

        _game.AssertOnTrack(Victim, 30);
        Assert.Empty(_game[Victim].Effects);
        Assert.Equal(EffectRemovalReason.Cured, _game.Single<EffectRemoved>().Reason);
        Assert.Equal(0, _game.State.ActiveSeat);
    }

    [Fact]
    public void Blocked_pawn_can_still_be_cured()
    {
        // Each pawn is six tiles behind the next one, and the first one is six tiles before the protected tile 0.
        var (ally, last) = (_game.Theirs(Trapper), _game.Theirs(Poisoner));
        _game.TurnOf(1).OnTrack(_game.Mine(Wizard), 0).At(_game.Theirs(Assassin), Board.HomeSteps);
        _game.OnTrack(ally, Board.TrackLength - 6).OnTrack(Victim, Board.TrackLength - 12).OnTrack(last, Board.TrackLength - 18).WithPoison(Victim, Shooter).Roll(6);

        Assert.Equal([new CurePawn(Victim), new UseAbility(last, _game.Mine(Wizard)), new UseAbility(ally, null), new EndTurn()],
            _game.Legal.Select(l => l.Action));
    }

    [Fact]
    public void Cure_needs_a_six_and_a_poisoned_pawn()
    {
        _game.TurnOf(1).OnTrack(Victim, 30).WithPoison(Victim, Shooter).OnTrack(_game.Theirs(Trapper), 40);
        Assert.False(new Scenario().TurnOf(1).Roll(6).Can(new CurePawn(Victim)));
        Assert.False(_game.Roll(5).Can(new CurePawn(Victim)));
    }

    [Theory]
    [InlineData(1, PawnZone.HomeLane)]
    [InlineData(6, PawnZone.Home)]
    public void Home_lane_removes_the_poison(int roll, PawnZone zone)
    {
        _game.TurnOf(1).At(Victim, Places.LastTrackStep).WithPoison(Victim, Shooter, 1).Roll(roll).Move(Victim);

        Assert.Equal(zone, _game[Victim].Location.Zone);
        Assert.Equal(EffectRemovalReason.EnteredHomeLane, _game.Single<EffectRemoved>().Reason);
    }
}

public sealed class PlaceTrapTests
{
    private readonly Scenario _game = new();
    private PawnRef MyTrapper => _game.Mine(Trapper);
    private PawnRef Enemy => _game.Theirs(Wizard);

    [Fact]
    public void Trap_is_visible_only_to_its_owner()
    {
        _game.OnTrack(MyTrapper, 5).Use(MyTrapper);

        Assert.Equal([new TrapState(MyTrapper, 5)], _game.State.Traps);
        Assert.Equal(2, _game[MyTrapper].AbilityUsesLeft);
        Assert.Equal([typeof(AbilityUsed), typeof(TrapPlaced)], _game.Events.Select(e => e.GetType()));
        Assert.All(_game.Emitted, e => Assert.Equal(0, e.OnlyVisibleToSeat));
    }

    [Fact]
    public void Enemy_that_enters_is_captured_and_the_use_returns()
    {
        _game.OnTrack(MyTrapper, 40).WithTrap(MyTrapper, 32).OnTrack(Enemy, 30).TurnOf(1).Roll(2);
        Assert.Empty(_game.Preview(new MovePawn(Enemy)).Captures);
        _game.Move(Enemy);

        _game.AssertInBase(Enemy);
        Assert.Empty(_game.State.Traps);
        Assert.Equal(3, _game[MyTrapper].AbilityUsesLeft);
        Assert.Equal(new TrapTriggered(MyTrapper, 32, Enemy), _game.Events[1]);
        Assert.Equal(new PawnCaptured(Enemy, new(PawnZone.Track, 32), MyTrapper, CaptureCause.Trap), _game.Events[2]);
        Assert.All(_game.Emitted, e => Assert.Null(e.OnlyVisibleToSeat));
    }

    [Fact]
    public void Trap_works_before_the_capture_and_protects_the_trapper()
    {
        _game.OnTrack(MyTrapper, 32).WithTrap(MyTrapper, 32).OnTrack(Enemy, 30).TurnOf(1).Roll(2);
        // The player sees a normal capture, so the preview does not reveal the trap.
        Assert.Equal([MyTrapper], _game.Preview(new MovePawn(Enemy)).Captures);
        _game.Move(Enemy);

        _game.AssertInBase(Enemy);
        _game.AssertOnTrack(MyTrapper, 32);
    }

    [Fact]
    public void Jumping_over_a_trap_and_own_pawns_do_not_trigger_it()
    {
        var ally = _game.Mine(Wizard);
        _game.OnTrack(MyTrapper, 40).WithTrap(MyTrapper, 32).OnTrack(ally, 31).OnTrack(Enemy, 30).Roll(1).Move(ally);
        _game.AssertOnTrack(ally, 32);
        _game.OnTrack(ally, 10).TurnOf(1);
        _game.State = _game.State with { Phase = TurnPhase.BeforeRoll };
        _game.Roll(3).Move(Enemy);

        _game.AssertOnTrack(Enemy, 33);
        Assert.Single(_game.State.Traps);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Places.EnemyStart)]
    [InlineData(Places.FirstLaneStep)]
    public void Cannot_be_placed_on_a_start_tile_or_the_home_lane(int steps) =>
        Assert.False(_game.At(MyTrapper, steps).Can(new UseAbility(MyTrapper, null)));

    [Fact]
    public void Only_one_own_trap_per_tile()
    {
        _game.OnTrack(MyTrapper, 5).WithTrap(MyTrapper, 5);
        Assert.False(_game.Can(new UseAbility(MyTrapper, null)));
    }

    [Fact]
    public void Placing_is_not_refused_because_of_a_hidden_enemy_trap()
    {
        _game.OnTrack(MyTrapper, 5).OnTrack(_game.Theirs(Trapper), 40).WithTrap(_game.Theirs(Trapper), 5);
        Assert.True(_game.Can(new UseAbility(MyTrapper, null)));
    }

    [Fact]
    public void Traps_disappear_when_the_trapper_is_captured()
    {
        _game.OnTrack(MyTrapper, 32).WithTrap(MyTrapper, 10).WithTrap(MyTrapper, 12).OnTrack(Enemy, 30).TurnOf(1).Roll(2).Move(Enemy);

        Assert.Empty(_game.State.Traps);
        Assert.Equal(3, _game[MyTrapper].AbilityUsesLeft);
        Assert.Equal([0, 0], _game.Emitted.Where(e => e.Event is TrapRemoved).Select(e => e.OnlyVisibleToSeat ?? -1));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 0)]
    public void Traps_stay_on_the_home_lane_and_disappear_in_home(int roll, int trapsLeft)
    {
        _game.At(MyTrapper, Board.HomeSteps - 3).WithTrap(MyTrapper, 10).Roll(roll).Move(MyTrapper);
        Assert.Equal(trapsLeft, _game.State.Traps.Count);
    }
}

public sealed class BackstabTests
{
    private readonly Scenario _game = new();
    private PawnRef MyAssassin => _game.Mine(Assassin);
    private PawnRef Enemy => _game.Theirs(Wizard);
    private UseAbility Stab => new(MyAssassin, Enemy);

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(-1, false)]
    public void Enemy_must_see_the_assassin_within_three_tiles(int distance, bool allowed) =>
        Assert.Equal(allowed, _game.OnTrack(Enemy, 30).OnTrack(MyAssassin, 30 + distance).Can(Stab));

    [Fact]
    public void Jumps_directly_behind_the_enemy_without_ending_the_turn()
    {
        _game.OnTrack(Enemy, 30).OnTrack(MyAssassin, 33);
        Assert.Equal(new LegalAction(Stab, new PawnLocation(PawnZone.Track, 29), []).Destination, _game.Preview(Stab).Destination);
        _game.Do(Stab);

        _game.AssertOnTrack(MyAssassin, 29);
        _game.AssertOnTrack(Enemy, 30);
        Assert.Equal((29, 0), (_game[MyAssassin].Steps, _game[MyAssassin].AbilityUsesLeft));
        Assert.Equal((0, TurnPhase.BeforeRoll), (_game.State.ActiveSeat, _game.State.Phase));
        Assert.Equal(new PawnTeleported(MyAssassin, new(PawnZone.Track, 33), new(PawnZone.Track, 29)), _game.Events[1]);
    }

    [Fact]
    public void Can_be_used_after_a_move()
    {
        _game.OnTrack(Enemy, 30).OnTrack(MyAssassin, 28).Roll(4).Move(MyAssassin);
        Assert.Equal(1, _game.Do(Stab).State.ActiveSeat);
        _game.AssertOnTrack(MyAssassin, 29);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Pawn_in_between_blocks_the_view(bool own)
    {
        var blocker = own ? _game.Mine(Trapper) : _game.Theirs(Trapper);
        Assert.False(_game.OnTrack(Enemy, 30).OnTrack(MyAssassin, 33).OnTrack(blocker, 31).Can(Stab));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tile_behind_the_enemy_must_be_free(bool own)
    {
        var blocker = own ? _game.Mine(Trapper) : _game.Theirs(Trapper);
        Assert.False(_game.OnTrack(Enemy, 30).OnTrack(MyAssassin, 33).OnTrack(blocker, 29).Can(Stab));
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Cannot_jump_before_its_own_start_tile(int tile, bool allowed) =>
        Assert.Equal(allowed, _game.OnTrack(Enemy, tile == 2 ? 0 : 1).OnTrack(MyAssassin, tile).Can(Stab));

    [Fact]
    public void Works_across_the_end_of_the_track_index()
    {
        _game.TurnOf(1);
        var (assassin, enemy) = (_game.Theirs(Assassin), _game.Mine(Wizard));
        _game.OnTrack(enemy, 0).OnTrack(assassin, 2).Use(assassin, enemy);
        _game.AssertOnTrack(assassin, Board.TrackLength - 1);
    }

    [Fact]
    public void Hidden_trap_behind_the_enemy_captures_the_assassin()
    {
        var trapper = _game.Theirs(Trapper);
        _game.OnTrack(trapper, 45).WithTrap(trapper, 29).OnTrack(Enemy, 30).OnTrack(MyAssassin, 33);
        Assert.Equal(new PawnLocation(PawnZone.Track, 29), _game.Preview(Stab).Destination);
        _game.Do(Stab);

        _game.AssertInBase(MyAssassin);
        Assert.Equal([typeof(AbilityUsed), typeof(PawnTeleported), typeof(TrapTriggered), typeof(PawnCaptured)], _game.Events.Select(e => e.GetType()));
    }
}
