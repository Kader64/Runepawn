using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;
using static Runepawn.Server.GameRules.Tests.Places;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Cannoneer and Boatswain.</summary>
public sealed class PirateTests
{
    // Cannoneer

    private readonly Scenario _cannon = new([Cannoneer, Trapper], [Wizard, Jester, Trapper, Phoenix]);
    private PawnRef Gun => _cannon.Mine(Cannoneer);
    private PawnRef Target => _cannon.Theirs(Wizard);
    private UseAbility Shot => new(Gun, Target);

    [Theory]
    [InlineData(6)]
    [InlineData(3)]
    // The recoil makes room for the enemy.
    [InlineData(2)]
    public void Cannonball_sends_the_enemy_back_stuns_it_and_moves_the_Cannoneer_back(int distance)
    {
        _cannon.OnTrack(Gun, 30).OnTrack(Target, 30 + distance);
        Assert.Equal(new PawnLocation(PawnZone.Track, 29), _cannon.Preview(Shot).Destination);

        _cannon.Do(Shot);
        _cannon.AssertOnTrack(Gun, 29);
        _cannon.AssertOnTrack(Target, 28 + distance);
        Assert.Equal(new StatusEffect(StatusEffects.Stunned, 1, Gun), Assert.Single(_cannon[Target].Effects));
        Assert.Equal((1, 3), (_cannon.State.ActiveSeat, _cannon[Gun].AbilityCooldownLeft));
        Assert.Equal([-1, -2], _cannon.Events.OfType<PawnMoved>().Select(moved => moved.Steps));
    }

    [Fact]
    public void Cannonball_hits_only_the_first_pawn_ahead_within_range()
    {
        Assert.False(_cannon.OnTrack(Gun, 30).OnTrack(Target, 37).Can(Shot));
        Assert.False(_cannon.OnTrack(Target, 27).Can(Shot));
        Assert.True(_cannon.OnTrack(Target, 35).Can(Shot));
        Assert.False(_cannon.OnTrack(_cannon.Mine(Trapper), 32).Can(Shot));
        Assert.False(_cannon.OnTrack(_cannon.Theirs(Jester), 31).Can(new UseAbility(Gun, _cannon.Theirs(Jester))));
    }

    [Fact]
    public void Pawns_that_have_no_tile_to_go_to_stay_and_the_enemy_is_still_stunned()
    {
        _cannon.At(Gun, 0).OnTrack(Target, 2);
        Assert.Null(_cannon.Preview(Shot).Destination);

        _cannon.Do(Shot);
        _cannon.AssertOnTrack(Gun, 0);
        _cannon.AssertOnTrack(Target, 2);
        Assert.Empty(_cannon.Events.OfType<PawnMoved>());
        Assert.Equal(StatusEffects.Stunned, Assert.Single(_cannon[Target].Effects).Id);
    }

    [Fact]
    public void Enemy_is_not_sent_before_its_start_tile()
    {
        _cannon.OnTrack(Gun, EnemyStart - 2).At(Target, 1).Do(Shot);
        Assert.Equal(1, _cannon[Target].Steps);
    }

    [Fact]
    public void Cannonball_can_send_the_enemy_into_a_trap_and_the_recoil_too()
    {
        var (mine, theirs) = (_cannon.Mine(Trapper), _cannon.Theirs(Trapper));
        _cannon.OnTrack(mine, 10).WithTrap(mine, 33).OnTrack(theirs, 40).WithTrap(theirs, 29).OnTrack(Gun, 30).OnTrack(Target, 35).Do(Shot);

        _cannon.AssertInBase(Gun);
        _cannon.AssertInBase(Target);
        Assert.Empty(_cannon.Events.OfType<EffectApplied>());
    }

    [Fact]
    public void Cannonball_does_not_stop_the_rebirth_of_a_Phoenix_that_it_sends_into_a_trap()
    {
        var (trapper, phoenix) = (_cannon.Mine(Trapper), _cannon.Theirs(Phoenix));
        _cannon.Draws = _ => 0;
        _cannon.OnTrack(trapper, 10).WithTrap(trapper, 33).OnTrack(Gun, 30).OnTrack(phoenix, 35).Use(Gun, phoenix);

        _cannon.AssertOnTrack(phoenix, EnemyStart);
        Assert.Empty(_cannon[phoenix].Effects);
    }

    [Fact]
    public void Shield_does_not_stop_a_cannonball()
    {
        _cannon.OnTrack(Gun, 30).OnTrack(Target, 35).Set(_cannon[Target] with { Effects = [new StatusEffect(StatusEffects.Shield, 2, Target)] }).Do(Shot);
        _cannon.AssertOnTrack(Target, 33);
        Assert.Contains(_cannon[Target].Effects, effect => effect.Id == StatusEffects.Stunned);
    }

    [Fact]
    public void Neither_pirate_works_from_the_home_lane()
    {
        var game = new Scenario([Cannoneer, Boatswain]);
        game.At(game.Mine(Cannoneer), FirstLaneStep).At(game.Mine(Boatswain), FirstLaneStep + 1).OnTrack(game.Theirs(Wizard), 2).OnTrack(game.Theirs(Poisoner), 46);
        Assert.Empty(game.Legal.Select(legal => legal.Action).OfType<UseAbility>());
    }

    // Boatswain

    private readonly Scenario _hook = new([Boatswain, Trapper], [Wizard, Jester, Poisoner, Trapper]);
    private PawnRef Puller => _hook.Mine(Boatswain);
    private PawnRef Enemy => _hook.Theirs(Wizard);
    private UseAbility Pull => new(Puller, Enemy);

    [Theory]
    [InlineData(35, 29)]
    [InlineData(31, 29)]
    [InlineData(25, 31)]
    [InlineData(29, 31)]
    public void Hook_pulls_an_enemy_to_the_other_side(int from, int to)
    {
        _hook.OnTrack(Puller, 30).OnTrack(Enemy, from).Do(Pull);

        _hook.AssertOnTrack(Enemy, to);
        _hook.AssertOnTrack(Puller, 30);
        Assert.Equal(to - from, _hook.Single<PawnMoved>().Steps);
        // It does not use the turn, and there is one use left.
        Assert.Equal((0, 1), (_hook.State.ActiveSeat, _hook[Puller].AbilityUsesLeft));
        Assert.True(_hook.Can(Pull));
    }

    [Theory]
    [InlineData(33, 29)]
    [InlineData(27, 31)]
    public void Boatswain_captures_the_enemy_when_the_other_side_is_taken(int from, int taken)
    {
        _hook.OnTrack(Puller, 30).OnTrack(Enemy, from).OnTrack(_hook.Mine(Trapper), taken);
        Assert.Equal([Enemy], _hook.Preview(Pull).Captures);

        _hook.Do(Pull);
        _hook.AssertInBase(Enemy);
        Assert.Equal(new PawnCaptured(Enemy, new(PawnZone.Track, 30), Puller, CaptureCause.Hook), _hook.Single<PawnCaptured>());
        Assert.Equal(1, _hook.State.Seats[0].Captures);
    }

    [Fact]
    public void Two_enemies_can_be_pulled_one_from_each_side()
    {
        var other = _hook.Theirs(Poisoner);
        _hook.OnTrack(Puller, 30).OnTrack(Enemy, 34).OnTrack(other, 26);
        Assert.Equal([Enemy, other], _hook.Legal.Select(legal => legal.Action).OfType<UseAbility>().Select(use => use.Target!.Value));
    }

    [Fact]
    public void Hook_needs_an_enemy_in_sight_that_is_not_a_Jester()
    {
        Assert.False(_hook.OnTrack(Puller, 30).OnTrack(Enemy, 36).Can(Pull));
        Assert.False(_hook.OnTrack(Enemy, 24).Can(Pull));
        Assert.True(_hook.OnTrack(Enemy, 34).Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Mine(Trapper), 32).Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Theirs(Jester), 28).Can(new UseAbility(Puller, _hook.Theirs(Jester))));
    }

    [Fact]
    public void Hook_cannot_pull_an_enemy_off_its_path()
    {
        // Behind the Boatswain is the tile before the enemy's start tile.
        Assert.False(_hook.OnTrack(Puller, EnemyStart).At(Enemy, 3).Can(Pull));
        // The enemy turns into its home lane right on the tile of the Boatswain.
        Assert.False(_hook.OnTrack(Puller, _hook.At(Enemy, LastTrackStep)[Enemy].Location.Index).At(Enemy, LastTrackStep - 3).Can(Pull));
    }

    [Fact]
    public void Shielded_enemy_can_be_pulled_but_not_captured()
    {
        _hook.OnTrack(Puller, 30).OnTrack(Enemy, 34).Set(_hook[Enemy] with { Effects = [new StatusEffect(StatusEffects.Shield, 2, Enemy)] });
        Assert.True(_hook.Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Mine(Trapper), 29).Can(Pull));
    }

    [Fact]
    public void Pulled_enemy_falls_into_a_trap()
    {
        var trapper = _hook.Mine(Trapper);
        _hook.OnTrack(trapper, 10).WithTrap(trapper, 29).OnTrack(Puller, 30).OnTrack(Enemy, 34).Do(Pull);
        _hook.AssertInBase(Enemy);
        Assert.Equal(CaptureCause.Trap, _hook.Single<PawnCaptured>().Cause);
    }
}
