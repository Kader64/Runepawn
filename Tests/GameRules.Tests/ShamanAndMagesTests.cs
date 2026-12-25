using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;
using static Runepawn.Server.GameRules.Tests.Places;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Shaman, Chronomancer and Runemage.</summary>
public sealed class ShamanAndMagesTests
{
    // Shaman

    [Fact]
    public void Shaman_gives_speed_when_an_enemy_captures_another_pawn()
    {
        var game = new Scenario([Shaman]);
        var (shaman, wizard, enemy) = (game.Mine(Shaman), game.Mine(Wizard), game.Theirs(Wizard));
        game.OnTrack(shaman, 5).OnTrack(wizard, 32).OnTrack(enemy, 30).TurnOf(1).Roll(2).Move(enemy);

        game.AssertInBase(wizard);
        Assert.Equal(new AbilityUsed(shaman, Contracts.Common.Abilities.AncestralSpirits, null), game.Single<AbilityUsed>());
        Assert.Equal([StatusEffects.Speed], game.State.Seats[0].WaitingEffects);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Shaman_does_nothing_off_the_track_or_when_it_is_captured_itself(bool onTrack, bool isVictim)
    {
        var game = new Scenario([Shaman]);
        if (onTrack) game.OnTrack(game.Mine(Shaman), 32);
        if (!isVictim) game.OnTrack(game.Mine(Wizard), 32);
        game.OnTrack(game.Theirs(Wizard), 30).TurnOf(1).Roll(2).Move(game.Theirs(Wizard));

        Assert.Single(game.Events.OfType<PawnCaptured>());
        Assert.Empty(game.State.Seats[0].WaitingEffects);
    }

    // Chronomancer

    [Fact]
    public void Chronomancer_sends_an_enemy_back_and_does_not_use_the_turn()
    {
        var game = new Scenario([Chronomancer]);
        var (chronomancer, enemy) = (game.Mine(Chronomancer), game.Theirs(Wizard));
        game.OnTrack(chronomancer, 5).OnTrack(enemy, 40).Use(chronomancer, enemy);

        game.AssertOnTrack(enemy, 37);
        Assert.Equal(-3, game.Single<PawnMoved>().Steps);
        Assert.Equal((0, 0), (game.State.ActiveSeat, game[chronomancer].AbilityUsesLeft));
    }

    [Fact]
    public void Chronomancer_cannot_aim_before_the_start_tile_at_a_taken_tile_or_at_a_Jester()
    {
        var game = new Scenario([Chronomancer], [Jester, Wizard, Poisoner, Trapper]);
        game.OnTrack(game.Mine(Chronomancer), 5)
            .OnTrack(game.Theirs(Jester), 40)
            .At(game.Theirs(Wizard), 2)
            .OnTrack(game.Theirs(Poisoner), 43)
            .At(game.Theirs(Trapper), 3);

        Assert.Equal([game.Theirs(Trapper)], game.Legal.Select(legal => legal.Action).OfType<UseAbility>().Select(use => use.Target!.Value));
        game.Use(game.Mine(Chronomancer), game.Theirs(Trapper)).AssertOnTrack(game.Theirs(Trapper), EnemyStart);
    }

    [Fact]
    public void Chronomancer_can_send_an_enemy_into_a_trap()
    {
        var game = new Scenario([Chronomancer, Trapper]);
        game.OnTrack(game.Mine(Chronomancer), 5).OnTrack(game.Mine(Trapper), 10).WithTrap(game.Mine(Trapper), 37)
            .OnTrack(game.Theirs(Wizard), 40).Use(game.Mine(Chronomancer), game.Theirs(Wizard));

        game.AssertInBase(game.Theirs(Wizard));
        Assert.Equal(CaptureCause.Trap, game.Single<PawnCaptured>().Cause);
    }

    // Runemage

    [Fact]
    public void Rune_shields_the_first_allied_pawn_that_stops_on_it()
    {
        var game = new Scenario([Runemage]);
        var (runemage, wizard, enemy) = (game.Mine(Runemage), game.Mine(Wizard), game.Theirs(Wizard));
        game.OnTrack(runemage, 10).OnTrack(wizard, 6).OnTrack(enemy, 7).Use(runemage);
        Assert.Equal([new RuneState(runemage, 10)], game.State.Runes);
        Assert.False(game.Can(new UseAbility(runemage, null)));

        game.Roll(5).Move(runemage);
        if (game.Can(new EndTurn())) game.Do(new EndTurn());
        // The rune does nothing for an enemy, which here goes past it.
        game.Roll(1).Move(enemy);
        if (game.Can(new EndTurn())) game.Do(new EndTurn());
        game.Roll(4).Move(wizard);

        Assert.Equal(new RuneUsed(runemage, 10, wizard), game.Single<RuneUsed>());
        Assert.Empty(game.State.Runes);
        if (game.State.ActiveSeat == 0) game.Do(new EndTurn());
        Assert.Equal(new StatusEffect(StatusEffects.Shield, 1, runemage), Assert.Single(game[wizard].Effects));
        game.Roll(2);
        Assert.False(game.Can(new MovePawn(enemy)));
    }

    [Fact]
    public void Rune_stays_under_an_enemy_and_vanishes_with_the_Runemage()
    {
        var game = new Scenario([Runemage]);
        var (runemage, enemy) = (game.Mine(Runemage), game.Theirs(Wizard));
        game.OnTrack(runemage, 30).OnTrack(enemy, 26);
        game.State = game.State with { Runes = [new RuneState(runemage, 28)] };

        game.TurnOf(1).Roll(2).Move(enemy);
        Assert.Single(game.State.Runes);
        Assert.Empty(game[enemy].Effects);

        game.TurnOf(1);
        game.State = game.State with { Phase = TurnPhase.BeforeRoll };
        game.Roll(2).Move(enemy);
        Assert.Empty(game.State.Runes);
        Assert.Equal(new RuneRemoved(runemage, 28), game.Single<RuneRemoved>());
    }

    [Fact]
    public void Rune_replaces_a_trap_and_needs_no_start_tile()
    {
        var game = new Scenario([Runemage, Trapper]);
        var runemage = game.Mine(Runemage);
        Assert.False(game.OnTrack(runemage, EnemyStart).Can(new UseAbility(runemage, null)));
        game.WithTrap(game.Mine(Trapper), 8).OnTrack(runemage, 8).Use(runemage);
        Assert.Empty(game.State.Traps);
        Assert.Equal([new RuneState(runemage, 8)], game.State.Runes);
        Assert.Equal([typeof(AbilityUsed), typeof(TrapRemoved), typeof(RunePlaced)], game.Events.Select(e => e.GetType()));
    }
}
