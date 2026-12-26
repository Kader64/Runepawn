using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;
using static Runepawn.Server.GameRules.Tests.Places;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Cannoneer, Boatswain and Captain.</summary>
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
    public void Cannonball_sends_the_enemy_back_and_stuns_it_while_the_Cannoneer_stays(int distance)
    {
        _cannon.OnTrack(Gun, 22).OnTrack(Target, 22 + distance);
        Assert.Null(_cannon.Preview(Shot).Destination);

        _cannon.Do(Shot);
        _cannon.AssertOnTrack(Gun, 22);
        _cannon.AssertOnTrack(Target, 20 + distance);
        Assert.Equal(new StatusEffect(StatusEffects.Stunned, 1, Gun), Assert.Single(_cannon[Target].Effects));
        Assert.Equal((1, 3), (_cannon.State.ActiveSeat, _cannon[Gun].AbilityCooldownLeft));
        Assert.Equal(-2, _cannon.Single<PawnMoved>().Steps);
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
    public void Enemy_that_has_no_tile_to_go_to_stays_and_is_still_stunned()
    {
        _cannon.At(Gun, 0).OnTrack(Target, 2);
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
    public void Cannonball_can_send_the_enemy_into_a_trap()
    {
        var trapper = _cannon.Mine(Trapper);
        _cannon.OnTrack(trapper, 10).WithTrap(trapper, 25).OnTrack(Gun, 22).OnTrack(Target, 27).Do(Shot);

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

    // Captain

    private readonly Scenario _order = new([Captain, Snowman], [Wizard, Jester, Poisoner, Trapper]);
    private PawnRef Leader => _order.Mine(Captain);
    private PawnRef Ally => _order.Mine(Snowman);

    /// <summary>One speed is 2 tiles here, see <see cref="Characters.Pinned"/>.</summary>
    private static StatusEffect Fast(PawnRef source, int power = 3, int moves = 1) => new(StatusEffects.Speed, moves, source) { Power = power };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Order_makes_one_move_of_an_own_pawn_much_longer(bool itself)
    {
        var target = itself ? Leader : Ally;
        _order.OnTrack(Leader, 5).OnTrack(Ally, 15).Use(Leader, target);
        Assert.Equal(Fast(Leader), Assert.Single(_order[target].Effects));
        Assert.Equal(1, _order[Leader].AbilityUsesLeft);
        Assert.Equal(TurnPhase.BeforeRoll, _order.State.Phase);

        var from = _order[target].Location.Index;
        _order.Roll(2).Move(target);
        _order.AssertOnTrack(target, from + 8);
        Assert.Empty(_order[target].Effects);
    }

    [Fact]
    public void Order_also_ends_a_cooldown()
    {
        _order.OnTrack(Leader, 5).OnTrack(Ally, 15).Set(_order[Ally] with { AbilityCooldownLeft = 2 }).Use(Leader, Ally);
        Assert.Equal(0, _order[Ally].AbilityCooldownLeft);
    }

    [Fact]
    public void Order_waits_for_the_pawn_while_another_one_moves()
    {
        _order.OnTrack(Leader, 5).OnTrack(Ally, 15).Use(Leader, Ally).Roll(2).Move(Leader);
        _order.AssertOnTrack(Leader, 7);
        Assert.Equal(Fast(Leader), Assert.Single(_order[Ally].Effects));
    }

    [Fact]
    public void Order_reaches_only_own_pawns_on_the_track_that_gain_something()
    {
        _order.OnTrack(Leader, 5).OnTrack(_order.Theirs(Wizard), 25);
        Assert.False(_order.Can(new UseAbility(Leader, Ally)));
        Assert.False(_order.Can(new UseAbility(Leader, _order.Theirs(Wizard))));

        _order.OnTrack(Ally, 15).Set(_order[Ally] with { Effects = [Fast(Ally)] });
        Assert.False(_order.Can(new UseAbility(Leader, Ally)));
        _order.Set(_order[Ally] with { AbilityCooldownLeft = 1 });
        Assert.True(_order.Can(new UseAbility(Leader, Ally)));
    }

    [Theory]
    [InlineData(1, 3, 3)]
    [InlineData(3, 1, 3)]
    [InlineData(4, 1, 4)]
    public void Stronger_speed_stays_whatever_its_length(int power, int moves, int left)
    {
        _order.OnTrack(Leader, 5).OnTrack(Ally, 15).Set(_order[Ally] with { AbilityCooldownLeft = 1, Effects = [Fast(Ally, power, moves)] }).Use(Leader, Ally);
        Assert.Equal(left, Assert.Single(_order[Ally].Effects).Power);
    }

    [Fact]
    public void Waiting_speed_does_not_add_up_with_the_order()
    {
        _order.OnTrack(Leader, 5).OnTrack(Ally, 15).Use(Leader, Ally);
        _order.State = _order.State with { Seats = [_order.State.Seats[0] with { WaitingEffects = [StatusEffects.Speed] }, .. _order.State.Seats.Skip(1)] };
        _order.Roll(1).Move(Ally);
        _order.AssertOnTrack(Ally, 22);
    }
}
