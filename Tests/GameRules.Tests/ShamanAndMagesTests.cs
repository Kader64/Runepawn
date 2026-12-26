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
        game.OnTrack(shaman, 5).OnTrack(wizard, 24).OnTrack(enemy, 22).TurnOf(1).Roll(2).Move(enemy);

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
        if (onTrack) game.OnTrack(game.Mine(Shaman), 24);
        if (!isVictim) game.OnTrack(game.Mine(Wizard), 24);
        game.OnTrack(game.Theirs(Wizard), 22).TurnOf(1).Roll(2).Move(game.Theirs(Wizard));

        Assert.Single(game.Events.OfType<PawnCaptured>());
        Assert.Empty(game.State.Seats[0].WaitingEffects);
    }

    // Chronomancer

    [Fact]
    public void Chronomancer_turns_back_the_last_move_whatever_was_rolled()
    {
        var game = new Scenario([Chronomancer]);
        var (chronomancer, enemy) = (game.Mine(Chronomancer), game.Theirs(Wizard));
        game.OnTrack(chronomancer, 5).OnTrack(enemy, 26).TurnOf(1).Roll(5).Move(enemy);
        if (game.State.ActiveSeat == 1) game.Do(new EndTurn());
        game.Use(chronomancer, enemy);

        game.AssertOnTrack(enemy, 26);
        Assert.Equal(-5, game.Single<PawnMoved>().Steps);
        Assert.Equal((0, 0), (game.State.ActiveSeat, game[chronomancer].AbilityUsesLeft));
        Assert.Null(game[enemy].StepsBeforeMove);
    }

    [Fact]
    public void Chronomancer_can_aim_only_at_a_move_forward_from_a_free_tile_and_not_at_a_Jester()
    {
        var game = new Scenario([Chronomancer], [Jester, Wizard, Poisoner, Trapper]);
        var trapper = game.Theirs(Trapper);
        game.OnTrack(game.Mine(Chronomancer), 5);
        // The Jester is immune, the tile of the Wizard is taken by the Trapper, and the Poisoner has jumped back or been pushed.
        Moved(game, game.Theirs(Jester), 12, 9);
        Moved(game, game.Theirs(Wizard), 8, 3);
        Moved(game, game.Theirs(Poisoner), 15, 16);
        Moved(game, trapper, 3, 0);

        Assert.Equal([trapper], game.Legal.Select(legal => legal.Action).OfType<UseAbility>().Select(use => use.Target!.Value));
        game.Use(game.Mine(Chronomancer), trapper).AssertOnTrack(trapper, EnemyStart);
    }

    [Fact]
    public void Pawn_that_has_just_left_the_base_has_no_move_to_turn_back()
    {
        var game = new Scenario([Chronomancer]);
        var enemy = game.Theirs(Wizard);
        game.OnTrack(game.Mine(Chronomancer), 5).TurnOf(1).Roll(6).Move(enemy);
        Assert.Null(game[enemy].StepsBeforeMove);

        game.Roll(2).Move(enemy);
        Assert.Equal(0, game[enemy].StepsBeforeMove);
    }

    [Fact]
    public void Charge_and_teleport_are_moves_too()
    {
        var game = new Scenario([Chivalry, Wizard]);
        game.OnTrack(game.Mine(Chivalry), 4).Use(game.Mine(Chivalry));
        Assert.Equal(4, game[game.Mine(Chivalry)].StepsBeforeMove);

        game.TurnOf(0).OnTrack(game.Mine(Wizard), 15).Use(game.Mine(Wizard), game.Mine(Chivalry));
        Assert.Equal(15, game[game.Mine(Wizard)].StepsBeforeMove);
    }

    [Fact]
    public void Chronomancer_can_send_an_enemy_into_a_trap()
    {
        var game = new Scenario([Chronomancer, Trapper]);
        var enemy = game.Theirs(Wizard);
        game.OnTrack(game.Mine(Chronomancer), 5).OnTrack(game.Mine(Trapper), 10).WithTrap(game.Mine(Trapper), EnemyStart + 9);
        Moved(game, enemy, 12, 9).Use(game.Mine(Chronomancer), enemy);

        game.AssertInBase(enemy);
        Assert.Equal(CaptureCause.Trap, game.Single<PawnCaptured>().Cause);
    }

    private static Scenario Moved(Scenario game, PawnRef pawn, int steps, int before)
    {
        game.At(pawn, steps);
        return game.Set(game[pawn] with { StepsBeforeMove = before });
    }

    // Runemage

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Runemage_shields_any_own_pawn_for_two_turns(bool itself)
    {
        var game = new Scenario([Runemage]);
        var (runemage, wizard, enemy) = (game.Mine(Runemage), game.Mine(Wizard), game.Theirs(Wizard));
        var shielded = itself ? runemage : wizard;
        game.OnTrack(runemage, 10).OnTrack(wizard, 28).OnTrack(enemy, itself ? 8 : 26).OnTrack(game.Mine(Poisoner), 30).Use(runemage, shielded);
        Assert.Equal(7, game[runemage].AbilityCooldownLeft);
        Assert.Equal(TurnPhase.BeforeRoll, game.State.Phase);

        // The turn in which it is given does not count.
        foreach (var left in new[] { 2, 1 })
        {
            game.Roll(1).Move(game.Mine(Poisoner));
            if (game.State.ActiveSeat == 0) game.Do(new EndTurn());
            Assert.Equal(new StatusEffect(StatusEffects.Shield, left, runemage), Assert.Single(game[shielded].Effects));
            game.Roll(2);
            Assert.False(game.Can(new MovePawn(enemy)));
            if (game.State.ActiveSeat == 1) game.Do(new EndTurn());
        }
        game.Roll(1).Move(game.Mine(Poisoner));
        if (game.State.ActiveSeat == 0) game.Do(new EndTurn());
        Assert.Empty(game[shielded].Effects);
    }

    [Fact]
    public void Runemage_reaches_only_own_pawns_on_the_track()
    {
        var game = new Scenario([Runemage]);
        game.At(game.Mine(Runemage), 5).OnTrack(game.Mine(Wizard), 20).OnTrack(game.Theirs(Wizard), 22);
        Assert.Equal([game.Mine(Runemage), game.Mine(Wizard)], game.Legal.Select(legal => legal.Action).OfType<UseAbility>().Where(use => use.Pawn == game.Mine(Runemage)).Select(use => use.Target!.Value).OrderBy(pawn => pawn.Slot));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Runemage_can_only_make_a_shield_longer(int turns, bool can)
    {
        var game = new Scenario([Runemage]);
        var (runemage, wizard) = (game.Mine(Runemage), game.Mine(Wizard));
        game.OnTrack(runemage, 10).OnTrack(wizard, 20).Set(game[wizard] with { Effects = [new(StatusEffects.Shield, turns, wizard)] });
        Assert.Equal(can, game.Can(new UseAbility(runemage, wizard)));
    }
}
