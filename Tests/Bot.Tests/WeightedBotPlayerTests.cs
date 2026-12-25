using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.Bot.AbilityUses;
using Xunit;
using static Runepawn.Server.Bot.Tests.BoardBuilder;

namespace Runepawn.Server.Bot.Tests;

public sealed class WeightedBotPlayerTests
{
    /// <summary>Tile where enemies start. An enemy with n steps stands n tiles further, so tests do not depend on the board size.</summary>
    private static readonly int EnemyStart = Board.StartTiles[2][1];

    private const int Lane = Board.TrackTilesPerPawn;
    private const int Home = Board.HomeSteps;

    /// <summary>Fixed here, so that a change of the balance file does not break the tests.</summary>
    private static readonly BotBalance Balance = new(
        PoisonTurns: 6, PullRange: 5, Souls: new Dictionary<int, int> { [2] = 3, [3] = 5, [4] = 7 }, StunTurns: 1,
        SnowballStunTurns: 1, RageTurns: 3, RebirthChance: stacks => Math.Min(1, 0.25 + stacks * 0.25), PushSteps: 3, RuneShieldTurns: 2,
        CannonPushSteps: 2, CannonStunTurns: 1,
        StarvationCaptures: total => (total + 1) / 2);

    private static readonly LegalAction Roll = Simple(new RollDice());
    private static readonly LegalAction Reroll = Simple(new RerollDice());
    private static readonly LegalAction End = Simple(new EndTurn());

    [Fact]
    public void Module_registers_the_bot()
    {
        using var services = new ServiceCollection().AddBot().BuildServiceProvider();

        Assert.Equal(new RollDice(), services.GetRequiredService<IBotPlayer>().ChooseAction(
            new BoardBuilder().View(TurnPhase.BeforeRoll), [Roll]));
    }

    [Fact]
    public void Empty_list_is_an_error() =>
        Assert.Throws<ArgumentException>(() => Choices(new BoardBuilder().View(TurnPhase.Finished)));

    [Fact]
    public void Entering_home_beats_a_longer_way_to_go()
    {
        var view = new BoardBuilder().With(0, 0, Home - 4).With(0, 1, 10).View(TurnPhase.ChooseMove, 4);

        AlwaysChooses(Move(0, Home), view, Move(1, 14));
    }

    [Fact]
    public void Capture_beats_plain_progress()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 6).With(0, 1, EnemyStart + 14).With(1, 0, 10)
            .View(TurnPhase.ChooseMove, 4);

        AlwaysChooses(Move(0, EnemyStart + 10, Enemy(0)), view, Move(1, EnemyStart + 18));
    }

    [Fact]
    public void More_advanced_enemy_is_captured_first()
    {
        // The advanced enemy stands on tile 14.
        var view = new BoardBuilder().With(0, 0, 10).With(0, 1, EnemyStart + 6)
            .With(1, 0, Board.TrackLength - EnemyStart + 14).With(1, 1, 10)
            .View(TurnPhase.ChooseMove, 4);

        AlwaysChooses(Move(0, 14, Enemy(0)), view, Move(1, EnemyStart + 10, Enemy(1)));
    }

    [Fact]
    public void Threatened_pawn_escapes()
    {
        // The enemy is 2 tiles behind the pawn. After the move it is 8 tiles behind.
        var view = new BoardBuilder().With(0, 0, EnemyStart + 4).With(0, 1, 5).With(1, 0, 2).View(TurnPhase.ChooseMove, 6);

        AlwaysChooses(Move(0, EnemyStart + 10), view, Move(1, 11));
    }

    [Fact]
    public void Pawn_does_not_run_from_a_Jester()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 4).With(0, 1, 5).With(1, 0, 2, PawnTypes.Jester)
            .View(TurnPhase.ChooseMove, 6);

        Assert.Equal(2, Choices(view, Move(0, EnemyStart + 10), Move(1, 11)).Count);
    }

    [Fact]
    public void Pawn_does_not_stop_in_front_of_an_enemy()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 1).With(0, 1, 5).With(1, 0, 2).View(TurnPhase.ChooseMove, 4);

        AlwaysChooses(Move(1, 9), view, Move(0, EnemyStart + 5));
    }

    [Fact]
    public void Enemy_that_turns_into_its_home_lane_is_no_danger()
    {
        // The enemy stands on the last tile of its lap, 4 tiles behind the pawn's new tile.
        var view = new BoardBuilder().With(0, 0, EnemyStart).With(0, 1, 5)
            .With(1, 0, Lane - 1).With(1, 1, Home).With(1, 2, Home).With(1, 3, Home).View(TurnPhase.ChooseMove, 2);

        Assert.Equal(2, Choices(view, Move(0, EnemyStart + 2), Move(1, 7)).Count);
    }

    [Fact]
    public void Leaving_the_base_beats_moving_by_six()
    {
        var view = new BoardBuilder().With(0, 0, 10).View(TurnPhase.ChooseMove, 6);

        AlwaysChooses(Move(1, 0), view, Move(0, 16));
    }

    [Fact]
    public void Advanced_poisoned_pawn_is_cured()
    {
        var view = new BoardBuilder().With(0, 0, 30, poison: 1).With(0, 1, 5).View(TurnPhase.ChooseMove, 6);

        AlwaysChooses(Simple(new CurePawn(Own(0))), view, Move(1, 11), Move(0, 36));
    }

    [Fact]
    public void Poisoned_pawn_enters_the_home_lane_instead_of_curing()
    {
        var view = new BoardBuilder().With(0, 0, Lane - 5, poison: 1).With(0, 1, 5).View(TurnPhase.ChooseMove, 6);

        AlwaysChooses(Move(0, Lane + 1), view, Simple(new CurePawn(Own(0))), Move(1, 11));
    }

    [Fact]
    public void Similar_moves_are_drawn_at_random()
    {
        var view = new BoardBuilder().With(0, 0, 10).With(0, 1, 20).View(TurnPhase.ChooseMove, 3);

        Assert.Equal(2, Choices(view, Move(0, 13), Move(1, 23)).Count);
    }

    [Fact]
    public void Reroll_is_used_only_after_a_poor_roll()
    {
        var view = new BoardBuilder().With(0, 0, 10).View(TurnPhase.ChooseMove, 1);

        AlwaysChooses(Reroll, view, Move(0, 11));
        AlwaysChooses(Reroll, view, End);
        AlwaysChooses(Move(0, 15), view, Reroll);
    }

    [Fact]
    public void Toxic_shot_hits_the_enemy_with_most_to_lose_after_the_move()
    {
        var board = new BoardBuilder().With(0, 0, 3, PawnTypes.Poisoner).With(1, 0, 2).With(1, 1, Lane - 30);
        var shots = new[] { Ability(0, Enemy(0)), Ability(0, Enemy(1)) };

        AlwaysChooses(Roll, board.View(TurnPhase.BeforeRoll), shots);
        AlwaysChooses(shots[1], board.View(TurnPhase.AfterMove), shots[0], End);
    }

    [Fact]
    public void Toxic_shot_is_saved_when_the_target_reaches_safety_first()
    {
        var view = new BoardBuilder().With(0, 0, 3, PawnTypes.Poisoner).With(1, 0, Lane - 6).View(TurnPhase.AfterMove);

        AlwaysChooses(End, view, Ability(0, Enemy(0)));
    }

    [Fact]
    public void Trap_is_placed_in_front_of_approaching_enemies()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 8, PawnTypes.Trapper).With(1, 0, 2).With(1, 1, 5).View(TurnPhase.AfterMove);

        AlwaysChooses(Ability(0), view, End);
    }

    [Theory]
    [InlineData(20)] // the enemy has already passed
    [InlineData(null)]
    public void Trap_is_saved_when_nobody_approaches(int? enemySteps)
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 8, PawnTypes.Trapper).With(1, 0, enemySteps).View(TurnPhase.AfterMove);

        AlwaysChooses(End, view, Ability(0));
    }

    [Fact]
    public void Trapper_on_its_trap_does_not_run()
    {
        var board = new BoardBuilder().With(0, 0, EnemyStart + 4, PawnTypes.Trapper).With(0, 1, 5).With(1, 0, 2);
        var moves = new[] { Move(0, EnemyStart + 6), Move(1, 7) };

        AlwaysChooses(moves[1], board.WithTrap(0, EnemyStart + 4).View(TurnPhase.ChooseMove, 2), moves[0]);
    }

    [Fact]
    public void Pawn_does_not_step_into_an_enemy_trap()
    {
        var board = new BoardBuilder().With(0, 0, 40).With(0, 1, 5).With(1, 0, 40, PawnTypes.Trapper).WithTrap(0, 42, seat: 1);

        AlwaysChooses(Move(1, 7), board.View(TurnPhase.ChooseMove, 2), Move(0, 42));
    }

    [Fact]
    public void Start_tile_is_as_dangerous_as_any_other()
    {
        // Both moves end 2 tiles before an enemy, but on its start tile a 6 of the pawns in its base is dangerous too.
        var view = new BoardBuilder().With(0, 0, EnemyStart - 2).With(0, 1, EnemyStart - 4).View(TurnPhase.ChooseMove, 2);

        AlwaysChooses(Move(1, EnemyStart - 2), view, Move(0, EnemyStart));
    }

    [Fact]
    public void Assassin_slips_behind_an_enemy_that_threatens_it()
    {
        // The enemy is 2 tiles behind the Assassin.
        var view = new BoardBuilder().With(0, 0, EnemyStart + 16, PawnTypes.Assassin).With(1, 0, 14).View(TurnPhase.AfterMove);

        AlwaysChooses(Ability(0, Enemy(0), toSteps: EnemyStart + 13), view, End);
    }

    [Fact]
    public void Wizard_swaps_only_to_save_a_poisoned_pawn()
    {
        var swap = Ability(0, Own(1), toSteps: 20);

        AlwaysChooses(Roll, new BoardBuilder().With(0, 0, 45, PawnTypes.Wizard).With(0, 1, 20)
            .View(TurnPhase.BeforeRoll), swap);
        AlwaysChooses(swap, new BoardBuilder().With(0, 0, Lane - 3, PawnTypes.Wizard).With(0, 1, 20, poison: 2)
            .View(TurnPhase.BeforeRoll), Roll);
    }

    [Fact]
    public void Pawn_does_not_stop_in_a_fire()
    {
        var board = new BoardBuilder().With(0, 0, 5).With(0, 1, 15).With(1, 0, EnemyStart + 2, PawnTypes.Inferno);
        var moves = new[] { Move(0, 8), Move(1, 18) };

        AlwaysChooses(moves[0], board.WithFire(18).View(TurnPhase.ChooseMove, 3), moves[1]);
        AlwaysChooses(moves[1], board.WithFire(8).View(TurnPhase.ChooseMove, 3), moves[0]);
    }

    [Fact]
    public void Pawn_does_not_stop_next_to_a_Siren()
    {
        // The Siren stands on tile EnemyStart + 10, too far behind the second pawn to reach it.
        var view = new BoardBuilder().With(0, 0, EnemyStart + 6).With(0, 1, EnemyStart + 16).With(1, 0, 10, PawnTypes.Siren)
            .View(TurnPhase.ChooseMove, 3);

        AlwaysChooses(Move(1, EnemyStart + 19), view, Move(0, EnemyStart + 9));
    }

    [Fact]
    public void Jester_does_not_mind_a_Siren()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 8, PawnTypes.Jester).With(0, 1, 5).With(1, 0, 12, PawnTypes.Siren)
            .View(TurnPhase.ChooseMove, 3);

        Assert.Equal(2, Choices(view, Move(0, EnemyStart + 11), Move(1, 8)).Count);
    }

    [Fact]
    public void Pawn_keeps_out_of_the_way_of_a_charge()
    {
        // Both moves end 2 tiles ahead of an enemy. The Cavalry on tile 33 does not need a 2, because the next corner is tile 39.
        var view = new BoardBuilder().With(0, 0, 32).With(0, 1, 44)
            .With(1, 0, 33 - EnemyStart, PawnTypes.Chivalry).With(1, 1, 45 - EnemyStart).View(TurnPhase.ChooseMove, 3);

        AlwaysChooses(Move(1, 47), view, Move(0, 35));
    }

    [Fact]
    public void Famine_enters_home_when_it_captures_more_than_a_move_does()
    {
        var board = new BoardBuilder().With(0, 0, Home - 4, PawnTypes.Famine).With(0, 1, EnemyStart + 6)
            .With(1, 0, 10).With(1, 1, 20).With(1, 2, 25);

        AlwaysChooses(Move(0, Home), board.View(TurnPhase.ChooseMove, 4), Move(1, EnemyStart + 10, Enemy(0)));
    }

    [Fact]
    public void Enemy_with_souls_is_captured_first()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 6).With(0, 1, EnemyStart + 16)
            .With(1, 0, 10, PawnTypes.SoulCollector).With(1, 1, 20).WithStacks(1, 0, 3).With(1, 2, 1)
            .View(TurnPhase.ChooseMove, 4);
        var plain = Move(1, EnemyStart + 20, Enemy(1));

        AlwaysChooses(plain, new BoardBuilder().With(0, 0, EnemyStart + 6).With(0, 1, EnemyStart + 16).With(1, 0, 10).With(1, 1, 20)
            .View(TurnPhase.ChooseMove, 4), Move(0, EnemyStart + 10, Enemy(0)));
        AlwaysChooses(Move(0, EnemyStart + 10, Enemy(0)), view, plain);
    }

    [Fact]
    public void Order_of_a_commander_is_judged_like_an_ability()
    {
        var view = new BoardBuilder().With(0, 0, 3).With(1, 0, 2).With(1, 1, Lane - 30).View(TurnPhase.AfterMove);
        LegalAction Order(int enemy) => Simple(new UseCommander(Own(0), Enemy(enemy)));
        var playbook = new Playbook(BotWeights.Default, Balance, new Dictionary<CommanderId, AbilityUse> { [Commanders.Oracle] = new HarmEnemy(StatusEffects.Poison, 6) });

        Assert.Equal(new UseCommander(Own(0), Enemy(1)),
            new WeightedBotPlayer(BotWeights.Default, Balance, new Random(1), playbook).ChooseAction(view, [End, Order(0), Order(1)]));
        AlwaysChooses(End, view, Order(0), Order(1));
    }

    [Fact]
    public void Berserker_rages_only_when_it_can_reach_its_home_lane()
    {
        LegalAction[] others = [Roll];
        AlwaysChooses(Ability(0), new BoardBuilder().With(0, 0, Lane - 6, PawnTypes.Berserker).View(TurnPhase.BeforeRoll), others);
        AlwaysChooses(Roll, new BoardBuilder().With(0, 0, 15, PawnTypes.Berserker).View(TurnPhase.BeforeRoll), Ability(0));
    }

    [Fact]
    public void Bot_expects_double_moves_of_everyone()
    {
        // Pawn 0 stops 8 tiles ahead of an enemy, which takes a double 4, and pawn 1 stops 5 tiles ahead, which takes a single 5.
        GameView View(bool isDouble) => new BoardBuilder(hasDoubleMoves: isDouble).With(0, 0, EnemyStart + 5).With(0, 1, 2)
            .With(1, 0, 6).With(1, 1, Board.TrackLength - EnemyStart + 6).View(TurnPhase.ChooseMove, 4);
        var (first, second) = (Move(0, EnemyStart + 14), Move(1, 11));
        AlwaysChooses(first, View(false), second);
        AlwaysChooses(second, View(true), first);

        // The rage lasts long enough only when the Berserker runs twice as fast.
        LegalAction[] others = [Roll];
        AlwaysChooses(Roll, new BoardBuilder().With(0, 0, Lane - 26, PawnTypes.Berserker).View(TurnPhase.BeforeRoll), Ability(0));
        AlwaysChooses(Ability(0), new BoardBuilder(hasDoubleMoves: true).With(0, 0, Lane - 26, PawnTypes.Berserker).View(TurnPhase.BeforeRoll), others);
    }

    [Fact]
    public void Snowball_hits_the_enemy_that_threatens_a_pawn()
    {
        // One enemy stands 3 tiles behind the bot's advanced pawn, the other is far away.
        var view = new BoardBuilder().With(0, 0, 5, PawnTypes.Snowman).WithCooldownAbility(0, 0).With(0, 1, EnemyStart + 13)
            .With(1, 0, 10).With(1, 1, 30).View(TurnPhase.AfterMove);

        AlwaysChooses(Ability(0, Enemy(0)), view, Ability(0, Enemy(1)), End);
    }

    [Fact]
    public void Alchemist_brews_whenever_it_can()
    {
        var view = new BoardBuilder().With(0, 0, 5, PawnTypes.Alchemist).WithCooldownAbility(0, 0).View(TurnPhase.BeforeRoll);

        AlwaysChooses(Ability(0), view, Roll);
    }

    [Fact]
    public void Chronomancer_sends_back_the_enemy_that_threatens_a_pawn()
    {
        // The first enemy is 4 tiles behind the Chronomancer, the second one has already passed it.
        var view = new BoardBuilder().With(0, 0, EnemyStart + 8, PawnTypes.Chronomancer).With(1, 0, 4).With(1, 1, 12).View(TurnPhase.AfterMove);

        AlwaysChooses(Ability(0, Enemy(0)), view, Ability(0, Enemy(1)), End);
    }

    [Fact]
    public void Cannoneer_shoots_only_when_it_saves_a_pawn()
    {
        // The enemy ahead is about to capture an advanced pawn, which the shot stuns it out of.
        var danger = new BoardBuilder().With(0, 0, EnemyStart + 4, PawnTypes.Cannoneer).With(0, 1, EnemyStart + 12).With(1, 0, 8);
        var calm = new BoardBuilder().With(0, 0, EnemyStart + 4, PawnTypes.Cannoneer).With(1, 0, 8);
        var shot = new LegalAction(new UseAbility(new(0, 0), Enemy(0)), new(PawnZone.Track, EnemyStart + 3), []);

        AlwaysChooses(shot, danger.View(TurnPhase.BeforeRoll), Roll);
        AlwaysChooses(Roll, calm.View(TurnPhase.BeforeRoll), shot);
    }

    [Fact]
    public void Boatswain_captures_with_the_hook_but_does_not_pull_danger_behind_itself()
    {
        var board = new BoardBuilder().With(0, 0, EnemyStart + 8, PawnTypes.Boatswain).With(0, 1, EnemyStart + 7).With(1, 0, 12);
        AlwaysChooses(Ability(0, Enemy(0)) with { Captures = [Enemy(0)] }, board.View(TurnPhase.AfterMove), End);

        var ahead = new BoardBuilder().With(0, 0, 40, PawnTypes.Boatswain).With(1, 0, 40 - EnemyStart + 3);
        AlwaysChooses(End, ahead.View(TurnPhase.AfterMove), Ability(0, Enemy(0)));
    }

    [Fact]
    public void Runemage_shields_the_pawn_in_the_greatest_danger()
    {
        var safe = new BoardBuilder().With(0, 0, 20, PawnTypes.Runemage).With(0, 1, 30);
        AlwaysChooses(End, safe.View(TurnPhase.AfterMove), Ability(0, new(0, 0)), Ability(0, new(0, 1)));

        var chased = new BoardBuilder().With(0, 0, 5, PawnTypes.Runemage).With(0, 1, EnemyStart + 10).With(1, 0, 7);
        AlwaysChooses(Ability(0, new(0, 1)), chased.View(TurnPhase.AfterMove), End, Ability(0, new(0, 0)));
    }

    [Fact]
    public void Shielded_pawn_does_not_run_away()
    {
        var view = new BoardBuilder().With(0, 0, EnemyStart + 4).WithEffect(0, 0, StatusEffects.Shield, 2).With(0, 1, 5).With(1, 0, 2)
            .View(TurnPhase.ChooseMove, 6);

        Assert.Equal(2, Choices(view, Move(0, EnemyStart + 10), Move(1, 11)).Count);
    }

    [Fact]
    public void Unknown_ability_is_used_only_when_nothing_else_is_allowed()
    {
        var view = new BoardBuilder().With(0, 0, 10).View(TurnPhase.AfterMove);

        AlwaysChooses(End, view, Ability(0));
        Assert.Contains(Choices(view, Ability(0), Ability(0, Enemy(0))), action => action is UseAbility);
    }

    [Fact]
    public void Chosen_action_is_always_one_of_the_given()
    {
        var random = new Random(1);
        PawnTypeId[] types = [.. PawnTypes.All, Plain];

        for (var i = 0; i < 20_000; i++)
        {
            var board = new BoardBuilder();
            foreach (var seat in new[] { 0, 1 })
                for (var slot = 0; slot < 4; slot++)
                {
                    int? steps = random.Next(4) == 0 ? null : random.Next(Board.HomeSteps + 1);
                    board.With(seat, slot, steps, types[random.Next(types.Length)], random.Next(4) == 0 ? random.Next(1, 7) : null);
                }
            if (random.Next(2) == 0) board.WithTrap(random.Next(4), random.Next(Board.TrackLength));

            var pool = new List<LegalAction> { Roll, Reroll, End };
            for (var slot = 0; slot < 4; slot++)
            {
                pool.Add(Move(slot, random.Next(Board.HomeSteps + 1), Enemy(random.Next(4))));
                pool.Add(Simple(new CurePawn(Own(slot))));
                pool.Add(Ability(slot, random.Next(2) == 0 ? null : new PawnRef(random.Next(2), random.Next(4)),
                    random.Next(2) == 0 ? null : random.Next(Board.TrackTilesPerPawn)));
            }
            var legal = pool.Where(_ => random.Next(3) == 0).DefaultIfEmpty(End).ToList();
            var view = board.View((TurnPhase)random.Next(3), random.Next(1, 7));

            Assert.Contains(new WeightedBotPlayer(BotWeights.Default, Balance, random).ChooseAction(view, legal),
                legal.Select(action => action.Action));
        }
    }

    private static void AlwaysChooses(LegalAction expected, GameView view, params LegalAction[] others) =>
        Assert.Equal([expected.Action], Choices(view, [expected, .. others]));

    /// <summary>Every action the bot picks over many draws.</summary>
    private static HashSet<GameAction> Choices(GameView view, params LegalAction[] legal)
    {
        var bot = new WeightedBotPlayer(BotWeights.Default, Balance, new Random(1));
        return [.. Enumerable.Range(0, 50).Select(_ => bot.ChooseAction(view, legal))];
    }
}
