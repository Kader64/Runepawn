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
        _cannon.OnTrack(Gun, 22).OnTrack(Target, 22 + distance);
        Assert.Equal(new PawnLocation(PawnZone.Track, 21), _cannon.Preview(Shot).Destination);

        _cannon.Do(Shot);
        _cannon.AssertOnTrack(Gun, 21);
        _cannon.AssertOnTrack(Target, 20 + distance);
        Assert.Equal(new StatusEffect(StatusEffects.Stunned, 1, Gun), Assert.Single(_cannon[Target].Effects));
        Assert.Equal((1, 3), (_cannon.State.ActiveSeat, _cannon[Gun].AbilityCooldownLeft));
        Assert.Equal([-1, -2], _cannon.Events.OfType<PawnMoved>().Select(moved => moved.Steps));
    }

    [Fact]
    public void Cannonball_hits_only_the_first_pawn_ahead_within_range()
    {
        Assert.False(_cannon.OnTrack(Gun, 22).OnTrack(Target, 29).Can(Shot));
        Assert.True(_cannon.OnTrack(Target, 27).Can(Shot));
        Assert.False(_cannon.OnTrack(_cannon.Mine(Trapper), 24).Can(Shot));
        Assert.False(_cannon.OnTrack(_cannon.Theirs(Jester), 23).Can(new UseAbility(Gun, _cannon.Theirs(Jester))));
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
        _cannon.OnTrack(mine, 10).WithTrap(mine, 25).OnTrack(theirs, 32).WithTrap(theirs, 21).OnTrack(Gun, 22).OnTrack(Target, 27).Do(Shot);

        _cannon.AssertInBase(Gun);
        _cannon.AssertInBase(Target);
        Assert.Empty(_cannon.Events.OfType<EffectApplied>());
    }

    [Fact]
    public void Cannonball_does_not_stop_the_rebirth_of_a_Phoenix_that_it_sends_into_a_trap()
    {
        var (trapper, phoenix) = (_cannon.Mine(Trapper), _cannon.Theirs(Phoenix));
        _cannon.Draws = _ => 0;
        _cannon.OnTrack(trapper, 10).WithTrap(trapper, 25).OnTrack(Gun, 22).OnTrack(phoenix, 27).Use(Gun, phoenix);

        _cannon.AssertOnTrack(phoenix, EnemyStart);
        Assert.Empty(_cannon[phoenix].Effects);
    }

    [Fact]
    public void Shield_does_not_stop_a_cannonball()
    {
        _cannon.OnTrack(Gun, 22).OnTrack(Target, 27).Set(_cannon[Target] with { Effects = [new StatusEffect(StatusEffects.Shield, 2, Target)] }).Do(Shot);
        _cannon.AssertOnTrack(Target, 25);
        Assert.Contains(_cannon[Target].Effects, effect => effect.Id == StatusEffects.Stunned);
    }

    [Fact]
    public void Neither_pirate_works_in_home()
    {
        var game = new Scenario([Cannoneer, Boatswain]);
        game.At(game.Mine(Cannoneer), Board.HomeSteps).At(game.Mine(Boatswain), Board.HomeSteps).OnTrack(game.Theirs(Wizard), 2).OnTrack(game.Theirs(Poisoner), 38);
        Assert.Empty(game.Legal.Select(legal => legal.Action).OfType<UseAbility>());
    }

    // Boatswain

    private readonly Scenario _hook = new([Boatswain, Trapper], [Wizard, Jester, Poisoner, Trapper]);
    private PawnRef Puller => _hook.Mine(Boatswain);
    private PawnRef Enemy => _hook.Theirs(Wizard);
    private UseAbility Pull => new(Puller, Enemy);

    [Theory]
    [InlineData(31, 25)]
    [InlineData(27, 25)]
    [InlineData(21, 27)]
    [InlineData(25, 27)]
    public void Hook_pulls_an_enemy_to_the_other_side(int from, int to)
    {
        _hook.OnTrack(Puller, 26).OnTrack(Enemy, from).Do(Pull);

        _hook.AssertOnTrack(Enemy, to);
        _hook.AssertOnTrack(Puller, 26);
        Assert.Equal(to - from, _hook.Single<PawnMoved>().Steps);
        // It does not use the turn, and there is one use left.
        Assert.Equal((0, 1), (_hook.State.ActiveSeat, _hook[Puller].AbilityUsesLeft));
        Assert.True(_hook.Can(Pull));
    }

    [Theory]
    [InlineData(29, 25)]
    [InlineData(23, 27)]
    public void Boatswain_captures_the_enemy_when_the_other_side_is_taken(int from, int taken)
    {
        _hook.OnTrack(Puller, 26).OnTrack(Enemy, from).OnTrack(_hook.Mine(Trapper), taken);
        Assert.Equal([Enemy], _hook.Preview(Pull).Captures);

        _hook.Do(Pull);
        _hook.AssertInBase(Enemy);
        Assert.Equal(new PawnCaptured(Enemy, new(PawnZone.Track, 26), Puller, CaptureCause.Hook), _hook.Single<PawnCaptured>());
        Assert.Equal(1, _hook.State.Seats[0].Captures);
    }

    [Fact]
    public void Two_enemies_can_be_pulled_one_from_each_side()
    {
        var other = _hook.Theirs(Poisoner);
        _hook.OnTrack(Puller, 26).OnTrack(Enemy, 30).OnTrack(other, 22);
        Assert.Equal([Enemy, other], _hook.Legal.Select(legal => legal.Action).OfType<UseAbility>().Select(use => use.Target!.Value));
    }

    [Fact]
    public void Hook_needs_an_enemy_in_sight_that_is_not_a_Jester()
    {
        Assert.False(_hook.OnTrack(Puller, 26).OnTrack(Enemy, 32).Can(Pull));
        Assert.False(_hook.OnTrack(Enemy, 20).Can(Pull));
        Assert.True(_hook.OnTrack(Enemy, 30).Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Mine(Trapper), 28).Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Theirs(Jester), 24).Can(new UseAbility(Puller, _hook.Theirs(Jester))));
    }

    [Fact]
    public void Hook_cannot_pull_an_enemy_off_its_path()
    {
        // Behind the Boatswain is the tile before the enemy's start tile.
        Assert.False(_hook.OnTrack(Puller, EnemyStart).At(Enemy, 3).Can(Pull));
        // The enemy enters home right from the tile of the Boatswain.
        Assert.False(_hook.OnTrack(Puller, _hook.At(Enemy, LastTrackStep)[Enemy].Location.Index).At(Enemy, LastTrackStep - 3).Can(Pull));
    }

    [Fact]
    public void Shielded_enemy_can_be_pulled_but_not_captured()
    {
        _hook.OnTrack(Puller, 26).OnTrack(Enemy, 30).Set(_hook[Enemy] with { Effects = [new StatusEffect(StatusEffects.Shield, 2, Enemy)] });
        Assert.True(_hook.Can(Pull));
        Assert.False(_hook.OnTrack(_hook.Mine(Trapper), 25).Can(Pull));
    }

    [Fact]
    public void Pulled_enemy_falls_into_a_trap()
    {
        var trapper = _hook.Mine(Trapper);
        _hook.OnTrack(trapper, 10).WithTrap(trapper, 25).OnTrack(Puller, 26).OnTrack(Enemy, 30).Do(Pull);
        _hook.AssertInBase(Enemy);
        Assert.Equal(CaptureCause.Trap, _hook.Single<PawnCaptured>().Cause);
    }
}
