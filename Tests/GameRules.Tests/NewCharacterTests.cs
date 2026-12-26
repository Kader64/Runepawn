using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;
using static Runepawn.Server.GameRules.Tests.Places;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Stun, shield and the guaranteed 6, and the characters that came with them.</summary>
public sealed class NewCharacterTests
{
    private static readonly StatusEffectId[] Potions = [StatusEffects.Speed, StatusEffects.Shield, StatusEffects.Renewal];

    // Stun

    [Fact]
    public void Snowball_stuns_an_enemy_for_its_next_turn_and_does_not_use_the_turn()
    {
        var game = new Scenario([Snowman]);
        var (snowman, enemy) = (game.Mine(Snowman), game.Theirs(Wizard));
        game.OnTrack(snowman, 5).OnTrack(enemy, 32).OnTrack(game.Theirs(Poisoner), 22).Use(snowman, enemy);

        Assert.Equal(new StatusEffect(StatusEffects.Stunned, 1, snowman), game.Single<EffectApplied>().Effect);
        Assert.Equal((0, 3), (game.State.ActiveSeat, game[snowman].AbilityCooldownLeft));

        game.Roll(2).Move(snowman);
        Assert.False(game.Can(new UseAbility(enemy, game.Theirs(Poisoner))));
        game.Roll(2);
        Assert.False(game.Can(new MovePawn(enemy)));
        game.Move(game.Theirs(Poisoner));
        if (game.Can(new EndTurn())) game.Do(new EndTurn());
        Assert.Empty(game[enemy].Effects);
    }

    [Fact]
    public void Snowball_can_only_be_aimed_at_a_pawn_on_the_track_that_is_not_immune()
    {
        var game = new Scenario([Snowman], [Jester, Wizard, Poisoner, Trapper]);
        game.OnTrack(game.Mine(Snowman), 5).OnTrack(game.Theirs(Jester), 32).At(game.Theirs(Wizard), Board.HomeSteps).OnTrack(game.Theirs(Poisoner), 22);

        Assert.Equal([game.Theirs(Poisoner)], game.Legal.Select(legal => legal.Action).OfType<UseAbility>().Select(use => use.Target!.Value));
    }

    // Shield

    [Fact]
    public void Shielded_pawn_cannot_be_captured_by_a_move()
    {
        var game = new Scenario([Wizard]);
        game.OnTrack(game.Mine(Wizard), 5);
        Shield(game, game.Theirs(Poisoner), 8).Roll(3);

        Assert.False(game.Can(new MovePawn(game.Mine(Wizard))));
    }

    [Fact]
    public void Charge_stops_before_a_shielded_pawn()
    {
        var game = new Scenario([Chivalry]);
        game.OnTrack(game.Mine(Chivalry), 3);
        Shield(game, game.Theirs(Poisoner), 6).Use(game.Mine(Chivalry));

        game.AssertOnTrack(game.Mine(Chivalry), 5);
        Assert.Empty(game[game.Mine(Chivalry)].Effects);
    }

    [Fact]
    public void Poison_that_ends_together_with_the_shield_does_not_capture()
    {
        var game = new Scenario([Wizard], [Poisoner]);
        var (wizard, poisoner) = (game.Mine(Wizard), game.Theirs(Poisoner));
        game.OnTrack(wizard, 5);
        game.Set(game[wizard] with { Effects = [new(StatusEffects.Shield, 1, wizard), new(StatusEffects.Poison, 1, poisoner)] });

        game.Roll(2).Move(wizard);

        game.AssertOnTrack(wizard, 7);
        Assert.Empty(game[wizard].Effects);
        Assert.Equal(new CaptureBlocked(wizard, poisoner, CaptureCause.Poison), game.Single<CaptureBlocked>());
    }

    [Fact]
    public void Trap_stays_under_a_shielded_pawn()
    {
        var game = new Scenario([Wizard]);
        Shield(game, game.Mine(Wizard), 5).WithTrap(game.Theirs(Trapper), 7).OnTrack(game.Theirs(Trapper), 22).Roll(2).Move(game.Mine(Wizard));

        game.AssertOnTrack(game.Mine(Wizard), 7);
        Assert.Single(game.State.Traps);
    }

    [Fact]
    public void Siren_pulls_a_shielded_pawn_only_up_to_her()
    {
        var game = new Scenario([Wizard], [Siren]);
        game.OnTrack(game.Theirs(Siren), 22).OnTrack(game.Mine(Poisoner), 10);
        Shield(game, game.Mine(Wizard), 23).Roll(1).Move(game.Mine(Poisoner));
        if (game.Can(new EndTurn())) game.Do(new EndTurn());

        Assert.Equal(1, game.State.ActiveSeat);
        game.AssertOnTrack(game.Mine(Wizard), 23);
    }

    [Fact]
    public void Famine_does_not_count_shielded_pawns()
    {
        var game = new Scenario([Famine]);
        game.At(game.Mine(Famine), Board.HomeSteps - 1).OnTrack(game.Theirs(Wizard), 22);
        Shield(game, game.Theirs(Poisoner), 20).Roll(1).Move(game.Mine(Famine));

        game.AssertInBase(game.Theirs(Wizard));
        game.AssertOnTrack(game.Theirs(Poisoner), 20);
    }

    // Berserker

    [Fact]
    public void Rage_gives_the_Berserker_one_more_roll_per_turn()
    {
        var game = new Scenario([Berserker]);
        var berserker = game.Mine(Berserker);
        game.OnTrack(berserker, 5).OnTrack(game.Mine(Wizard), 32).Use(berserker);
        Assert.Equal([(StatusEffects.ExtraRoll, 3), (StatusEffects.Bleeding, 3)], Left());

        game.Roll(2).Move(berserker);
        Assert.Equal(berserker, game.Single<ExtraRollGranted>().OnlyFor);
        game.Roll(3);
        Assert.False(game.Can(new MovePawn(game.Mine(Wizard))));
        game.Move(berserker);

        game.AssertOnTrack(berserker, 10);
        Assert.Empty(game.Events.OfType<ExtraRollGranted>());
        Assert.Equal(1, game.State.ActiveSeat);
        Assert.Equal([(StatusEffects.ExtraRoll, 2), (StatusEffects.Bleeding, 2)], Left());

        IEnumerable<(StatusEffectId, int?)> Left() => game[berserker].Effects.Select(effect => (effect.Id, effect.TurnsLeft));
    }

    [Fact]
    public void Rage_can_start_only_before_the_roll()
    {
        var game = new Scenario([Berserker, SoulCollector]);
        var (berserker, collector) = (game.Mine(Berserker), game.Mine(SoulCollector));
        var rage = new UseAbility(berserker, null);
        game.OnTrack(berserker, 5).OnTrack(collector, 20).Set(game[collector] with { Effects = [new(StatusEffects.ExtraRoll, null, collector)] });
        Assert.True(game.Can(rage));

        Assert.False(game.Roll(2).Can(rage));
        // The roll that follows is only for the Soul Collector.
        Assert.False(game.Move(collector).Can(rage));
        game.Roll(2).Move(collector);
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Rage_can_start_before_the_extra_roll_for_leaving_the_base()
    {
        var game = new Scenario([Berserker]);
        game.OnTrack(game.Mine(Berserker), 5).Roll(6).Move(game.Mine(Wizard));

        Assert.True(game.Can(new UseAbility(game.Mine(Berserker), null)));
    }

    [Fact]
    public void Move_of_another_pawn_gives_no_extra_roll_during_the_rage()
    {
        var game = new Scenario([Berserker]);
        game.OnTrack(game.Mine(Berserker), 5).OnTrack(game.Mine(Wizard), 32).Use(game.Mine(Berserker)).Roll(2).Move(game.Mine(Wizard));

        Assert.Empty(game.Events.OfType<ExtraRollGranted>());
        // The turn counts for the bleeding, but the extra rolls wait for the Berserker.
        Assert.Equal([3, 2], game[game.Mine(Berserker)].Effects.Select(effect => effect.TurnsLeft));
    }

    [Fact]
    public void A_6_does_not_cure_bleeding_but_still_cures_poison()
    {
        var game = Raging(turnsLeft: 2, steps: 20);
        var berserker = game.Mine(Berserker);
        Assert.False(game.Roll(6).Can(new CurePawn(berserker)));

        game = Raging(turnsLeft: 2, steps: 20);
        game.Set(game[berserker] with { Effects = [new(StatusEffects.Bleeding, 2, berserker), new(StatusEffects.Poison, 4, game.Theirs(Poisoner))] })
            .Roll(6).Do(new CurePawn(berserker));
        Assert.Equal(new StatusEffect(StatusEffects.Bleeding, 1, berserker), Assert.Single(game[berserker].Effects));
    }

    [Fact]
    public void Shield_saves_a_pawn_from_the_end_of_its_bleeding()
    {
        var game = Raging(turnsLeft: 1, steps: 20);
        var berserker = game.Mine(Berserker);
        game.OnTrack(game.Mine(Wizard), 5).Set(game[berserker] with { Effects = [new(StatusEffects.Shield, 1, berserker), new(StatusEffects.Bleeding, 1, berserker)] })
            .Roll(2).Move(game.Mine(Wizard));

        game.AssertOnTrack(berserker, 20);
        Assert.Equal(CaptureCause.Bleeding, game.Single<CaptureBlocked>().Cause);
    }

    [Fact]
    public void Berserker_is_captured_when_the_bleeding_ends_on_the_track()
    {
        var game = Raging(turnsLeft: 1, steps: 20);
        game.Roll(2).Move(game.Mine(Berserker)).Roll(2).Move(game.Mine(Berserker));

        game.AssertInBase(game.Mine(Berserker));
        Assert.Equal(CaptureCause.Bleeding, game.Single<PawnCaptured>().Cause);
        Assert.Equal(1, game[game.Mine(Berserker)].AbilityUsesLeft);
    }

    [Fact]
    public void Berserker_in_home_is_safe()
    {
        var game = Raging(turnsLeft: 1, steps: LastTrackStep - 1);
        game.Roll(1).Move(game.Mine(Berserker));
        Assert.Single(game.Events.OfType<ExtraRollGranted>());
        game.Roll(4).Move(game.Mine(Berserker));

        Assert.Equal(PawnZone.Home, game[game.Mine(Berserker)].Location.Zone);
        Assert.Empty(game[game.Mine(Berserker)].Effects);
        Assert.All(game.Events.OfType<EffectRemoved>(), removed => Assert.Equal(EffectRemovalReason.ReachedHome, removed.Reason));
    }

    // Phoenix

    [Theory]
    [InlineData(0, 24, true)]
    [InlineData(0, 25, false)]
    [InlineData(2, 74, true)]
    [InlineData(2, 75, false)]
    [InlineData(3, 99, true)]
    public void Phoenix_returns_to_its_start_tile_with_a_chance_that_grows_with_stacks(int stacks, int drawn, bool returns)
    {
        var (game, phoenix) = CapturedPhoenix(stacks, drawn, phoenixAt: 30);

        Assert.Equal(0, game[phoenix].Stacks);
        if (returns)
        {
            game.AssertOnTrack(phoenix, EnemyStart);
            Assert.Equal(new PawnReborn(phoenix, new PawnLocation(PawnZone.Track, EnemyStart)), game.Single<PawnReborn>());
            Assert.Null(game.State.Seats[1].TurnsToSureSix);
        }
        else game.AssertInBase(phoenix);
    }

    [Fact]
    public void Phoenix_captured_on_its_own_start_tile_does_not_return()
    {
        var (game, phoenix) = CapturedPhoenix(stacks: 3, drawn: 0, phoenixAt: EnemyStart);

        game.AssertInBase(phoenix);
    }

    [Fact]
    public void Phoenix_gets_a_stack_only_for_its_own_captures()
    {
        var game = new Scenario([Phoenix]);
        var phoenix = game.Mine(Phoenix);
        game.OnTrack(phoenix, 5).OnTrack(game.Mine(Wizard), 15).OnTrack(game.Theirs(Wizard), 7).OnTrack(game.Theirs(Poisoner), 17);

        game.Roll(2).Move(game.Mine(Wizard));
        Assert.Equal(0, game[phoenix].Stacks);
        game.TurnOf(0);
        game.State = game.State with { Phase = TurnPhase.BeforeRoll };
        game.Roll(2).Move(phoenix);
        Assert.Equal(1, game[phoenix].Stacks);
    }

    // Alchemist

    [Fact]
    public void Speed_lengthens_the_next_move_only()
    {
        var game = Brewed(StatusEffects.Speed);
        var wizard = game.Mine(Wizard);
        game.OnTrack(wizard, 5).Roll(3);
        Assert.Equal(new PawnLocation(PawnZone.Track, 10), game.Preview(new MovePawn(wizard)).Destination);
        game.Move(wizard);

        game.AssertOnTrack(wizard, 10);
        Assert.Equal((5, 0), (game.Single<PawnMoved>().Steps, game.Single<PawnMoved>().BonusSteps));
        Assert.Equal(new WaitingEffectUsed(0, StatusEffects.Speed, wizard), game.Single<WaitingEffectUsed>());
        Assert.Empty(game.State.Seats[0].WaitingEffects);
    }

    /// <summary>Otherwise a player whose last pawn stands right before home could never enter it.</summary>
    [Fact]
    public void Speed_does_not_keep_a_pawn_out_of_home()
    {
        var game = Brewed(StatusEffects.Speed);
        game.At(game.Mine(Wizard), Board.HomeSteps - 1).Roll(1).Move(game.Mine(Wizard));

        Assert.Equal(PawnZone.Home, game[game.Mine(Wizard)].Location.Zone);
        Assert.Empty(game.State.Seats[0].WaitingEffects);
    }

    [Fact]
    public void Shield_potion_protects_the_moved_pawn_from_a_trap_and_until_the_owners_next_turn_ends()
    {
        var game = Brewed(StatusEffects.Shield);
        var wizard = game.Mine(Wizard);
        game.OnTrack(wizard, 5).OnTrack(game.Theirs(Trapper), 22).WithTrap(game.Theirs(Trapper), 8).OnTrack(game.Theirs(Poisoner), 3).Roll(3).Move(wizard);
        // The number that the player sees is right at once and does not change at the end of this turn.
        Assert.Equal(1, game.Single<EffectApplied>().Effect.TurnsLeft);
        Assert.Empty(game.Events.OfType<EffectTicked>());
        if (game.Can(new EndTurn())) game.Do(new EndTurn());

        game.AssertOnTrack(wizard, 8);
        Assert.Equal(new StatusEffect(StatusEffects.Shield, 1, wizard), Assert.Single(game[wizard].Effects));
        game.Roll(5);
        Assert.False(game.Can(new MovePawn(game.Theirs(Poisoner))));
    }

    [Fact]
    public void Renewal_ends_a_cooldown_and_gives_back_no_uses()
    {
        var game = Brewed(StatusEffects.Renewal);
        Assert.Equal(3, game[game.Mine(Alchemist)].AbilityCooldownLeft);
        game.Roll(3).Move(game.Mine(Alchemist));
        Assert.True(game.Can(new UseAbility(game.Mine(Alchemist), null)));

        // The first moved pawn uses it up, also one without a cooldown.
        game = Brewed(StatusEffects.Renewal);
        var wizard = game.Mine(Wizard);
        game.OnTrack(wizard, 5);
        game.Set(game[wizard] with { AbilityUsesLeft = 0 }).Roll(3).Move(wizard);
        Assert.Equal(0, game[wizard].AbilityUsesLeft);
        Assert.Empty(game.State.Seats[0].WaitingEffects);
    }

    [Fact]
    public void Potion_waits_while_a_pawn_leaves_the_base()
    {
        var game = Brewed(StatusEffects.Speed);
        game.Roll(6).Move(game.Mine(Wizard));

        game.AssertOnTrack(game.Mine(Wizard), 0);
        Assert.Equal([StatusEffects.Speed], game.State.Seats[0].WaitingEffects);
    }

    // Guaranteed 6

    [Fact]
    public void Player_without_pawns_on_the_board_gets_a_6_after_three_turns_without_an_exit()
    {
        var game = new Scenario();
        for (var turn = 0; turn < 3; turn++)
        {
            Assert.Equal(3 - turn, game.State.Seats[0].TurnsToSureSix);
            game.PassTurn().PassTurn();
        }

        game.Roll(1);

        Assert.Equal(new DiceRolled(0, 6, false, IsSure: true), game.Single<DiceRolled>());
        game.Move(game.Mine(Wizard));
        Assert.Null(game.State.Seats[0].TurnsToSureSix);
        Assert.False(game.Roll(2).Single<DiceRolled>().IsSure);
    }

    [Fact]
    public void Count_starts_again_when_the_last_pawn_leaves_the_board()
    {
        var game = new Scenario([Wizard]);
        game.OnTrack(game.Mine(Wizard), 5).OnTrack(game.Theirs(Poisoner), 3);
        game.State = game.State with { Seats = [.. game.State.Seats.Select(seat => seat with { TurnsToSureSix = null })] };
        game.TurnOf(1).Roll(2).Move(game.Theirs(Poisoner));

        Assert.Equal(3, game.State.Seats[0].TurnsToSureSix);
    }

    [Fact]
    public void Herald_gives_a_6_at_once_and_Oracle_cannot_repeat_a_guaranteed_one()
    {
        var herald = new Scenario(commander: Characters.Herald);
        Assert.True(herald.Roll(2).Single<DiceRolled>().IsSure);
        Assert.Equal(new CommanderUsed(0, Contracts.Common.Commanders.Herald), herald.Single<CommanderUsed>());

        var oracle = new Scenario().WithRerolls(1);
        oracle.State = oracle.State with { Seats = [.. oracle.State.Seats.Select(seat => seat with { TurnsToSureSix = 0 })] };
        Assert.False(oracle.Roll(2).Can(new RerollDice()));
    }

    private static Scenario Shield(Scenario game, PawnRef pawn, int tile)
    {
        game.OnTrack(pawn, tile);
        return game.Set(game[pawn] with { Effects = [new StatusEffect(StatusEffects.Shield, 2, pawn)] });
    }

    private static Scenario Raging(int turnsLeft, int steps)
    {
        var game = new Scenario([Berserker]);
        var berserker = game.Mine(Berserker);
        game.At(berserker, steps);
        return game.Set(game[berserker] with { AbilityUsesLeft = 0, Effects = [new(StatusEffects.ExtraRoll, 3, berserker), new(StatusEffects.Bleeding, turnsLeft, berserker)] });
    }

    private static (Scenario Game, PawnRef Phoenix) CapturedPhoenix(int stacks, int drawn, int phoenixAt)
    {
        var game = new Scenario([Wizard], [Phoenix]) { Draws = _ => drawn };
        var phoenix = game.Theirs(Phoenix);
        game.OnTrack(game.Mine(Wizard), phoenixAt - 2).OnTrack(phoenix, phoenixAt);
        game.Set(game[phoenix] with { Stacks = stacks }).Roll(2).Move(game.Mine(Wizard));
        return (game, phoenix);
    }

    /// <summary>The Alchemist on tile 20 has just brewed this potion, before the roll.</summary>
    private static Scenario Brewed(StatusEffectId potion)
    {
        var game = new Scenario([Alchemist]) { Draws = _ => Array.IndexOf(Potions, potion) };
        game.OnTrack(game.Mine(Alchemist), 20).Use(game.Mine(Alchemist));
        Assert.Equal(new WaitingEffectAdded(0, potion, game.Mine(Alchemist)), game.Single<WaitingEffectAdded>());
        return game;
    }
}
