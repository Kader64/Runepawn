using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

public sealed class TurnTests
{
    private static readonly IGameRules Rules = new GameRulesEngine(Scenario.Rulebook);
    private static readonly MatchLoadout Loadout = Characters.Pinned.Loadout(Wolf, Jester, Wizard, Trapper);

    [Fact]
    public void New_match_starts_with_all_pawns_in_base()
    {
        var game = Rules.CreateGame(new MatchSetup([Loadout, Loadout], 1));

        Assert.Equal(1, game.State.ActiveSeat);
        Assert.Equal(TurnPhase.BeforeRoll, game.State.Phase);
        Assert.All(game.State.Seats.SelectMany(s => s.Pawns), p => Assert.Equal(PawnZone.StartBase, p.Location.Zone));
        Assert.Equal([null, null, 2, 3], game.State.Seats[0].Pawns.Select(p => p.AbilityUsesLeft));
        Assert.Equal(1, game.State.Seats[0].CommanderUsesLeft);
        Assert.Equal([new GameStarted(1), new TurnStarted(1, 1, 1)], game.Events.Select(e => e.Event));
    }

    [Fact]
    public void Wrong_setup_is_rejected()
    {
        var duplicate = Characters.Pinned.Loadout(Wolf, Wolf, Wizard, Trapper);
        var wrongKind = Loadout with { Pawns = [.. Loadout.Pawns.Skip(1), Characters.Pinned.Pawn(Wolf) with { Ability = Characters.Pinned.Pawn(Poisoner).Ability }] };
        var commander = Loadout with { Commander = Characters.Oracle with { Id = new CommanderId("unknown") } };

        Assert.Throws<ArgumentException>(() => Rules.CreateGame(new MatchSetup([Loadout], 0)));
        Assert.Throws<ArgumentException>(() => Rules.CreateGame(new MatchSetup([Loadout, Loadout], 2)));
        foreach (var bad in new[] { duplicate, wrongKind, commander, Characters.Pinned.Loadout(Wolf, Jester, Wizard) })
            Assert.Throws<ArgumentException>(() => Rules.CreateGame(new MatchSetup([Loadout, bad], 0)));
    }

    [Fact]
    public void Module_registers_the_rules() =>
        Assert.NotNull(new ServiceCollection().AddGameRules().BuildServiceProvider().GetService<IGameRules>());

    [Fact]
    public void Only_the_active_player_may_act()
    {
        var game = new Scenario();
        Assert.Equal(ErrorCode.NotYourTurn, Rules.Apply(game.State, 1, new RollDice(), 3, _ => 0).Error?.Code);
    }

    [Fact]
    public void Illegal_action_is_rejected()
    {
        var game = new Scenario();
        foreach (var action in new GameAction[] { new MovePawn(new(0, 0)), new EndTurn(), new RerollDice(), new CurePawn(new(0, 0)), new UseAbility(new(0, 9), null) })
            Assert.Equal(ErrorCode.IllegalAction, Rules.Apply(game.State, 0, action, null, _ => 0).Error?.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(7)]
    public void Wrong_dice_from_the_server_throw(int? dice) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Rules.Apply(new Scenario().State, 0, new RollDice(), dice, _ => 0));

    [Fact]
    public void Turn_passes_when_nothing_can_be_done()
    {
        var game = new Scenario().Roll(3);

        Assert.Equal([new DiceRolled(0, 3, false), new TurnEnded(0), new TurnStarted(1, 2, 1)], game.Events);
        Assert.Equal(TurnPhase.BeforeRoll, game.State.Phase);
        Assert.Null(game.State.Roll);
    }

    [Fact]
    public void Round_grows_when_everyone_has_had_a_turn()
    {
        var game = new Scenario(players: 3);
        // The match was started by the last seat, so a round ends with seat 1.
        game.State = game.State with { ActiveSeat = 2, StartingSeat = 2 };

        game.PassTurn().PassTurn();
        Assert.Equal((1, 1), (game.State.ActiveSeat, game.State.Round));
        game.PassTurn();
        Assert.Equal((2, 2), (game.State.ActiveSeat, game.State.Round));
        Assert.Equal(new TurnStarted(2, 4, 2), game.Events[^1]);
        Assert.Equal(2, new GameRulesEngine(Scenario.Rulebook).GetView(game.State, 0).Round);
    }

    [Fact]
    public void Round_grows_also_after_the_player_who_began_has_finished()
    {
        var game = new Scenario(players: 3);
        foreach (var pawn in game.State.Seats[0].Pawns) game.At(pawn.Pawn, Board.HomeSteps);
        game.State = game.State with { ActiveSeat = 1, FinishedSeats = [0] };

        game.PassTurn();
        Assert.Equal((2, 1), (game.State.ActiveSeat, game.State.Round));
        game.PassTurn();
        Assert.Equal((1, 2), (game.State.ActiveSeat, game.State.Round));
    }

    [Fact]
    public void Turn_ends_after_a_move_when_no_ability_is_left()
    {
        var game = new Scenario();
        var wizard = game.Mine(Wizard);
        game.OnTrack(wizard, 5).Roll(3).Move(wizard);

        game.AssertOnTrack(wizard, 8);
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Active_ability_keeps_the_turn_open_after_a_move()
    {
        var game = new Scenario();
        var trapper = game.Mine(Trapper);
        game.OnTrack(trapper, 5).Roll(3).Move(trapper);

        Assert.Equal(TurnPhase.AfterMove, game.State.Phase);
        Assert.Equal([new UseAbility(trapper, null), new EndTurn()], game.Legal.Select(l => l.Action));
        game.Do(new EndTurn());
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Active_ability_is_available_when_the_roll_allows_no_move()
    {
        var game = new Scenario();
        var poisoner = game.Mine(Poisoner);
        var enemy = game.Theirs(Wizard);
        // The pawn right ahead is stunned and stands on the only tile that the roll reaches.
        var blocker = game.Mine(Trapper);
        game.At(poisoner, 10).At(blocker, 15).OnTrack(enemy, 30);
        game.Set(game[blocker] with { Effects = [new(StatusEffects.Stunned, 1, enemy)] }).Roll(5);

        Assert.Equal(TurnPhase.AfterMove, game.State.Phase);
        Assert.Equal([new UseAbility(poisoner, enemy), new EndTurn()], game.Legal.Select(l => l.Action));
        Assert.Equal(1, game.Use(poisoner, enemy).State.ActiveSeat);
    }

    [Fact]
    public void Ability_used_after_a_roll_without_a_move_closes_the_roll()
    {
        var game = new Scenario().WithRerolls(1);
        var trapper = game.Mine(Trapper);
        // Each pawn is two tiles behind the next one, and the first one is stunned.
        var first = game.Mine(Assassin);
        game.At(trapper, 10).At(game.Mine(Wizard), 12).At(game.Mine(Poisoner), 14).At(first, 16);
        game.Set(game[first] with { Effects = [new(StatusEffects.Stunned, 1, game.Theirs(Wizard))] }).Roll(2);
        Assert.Equal([new RerollDice(), new UseAbility(trapper, null), new EndTurn()], game.Legal.Select(l => l.Action));

        Assert.Equal(1, game.Use(trapper).State.ActiveSeat);
    }

    [Fact]
    public void No_ability_between_the_roll_and_the_move()
    {
        var game = new Scenario();
        var trapper = game.Mine(Trapper);
        game.OnTrack(trapper, 5);

        Assert.True(game.Can(new UseAbility(trapper, null)));
        Assert.Equal([new MovePawn(trapper)], game.Roll(2).Legal.Select(l => l.Action));
    }

    [Fact]
    public void Leaving_the_base_needs_a_six_and_gives_an_extra_roll()
    {
        var game = new Scenario();
        var wizard = game.Mine(Wizard);
        Assert.Equal(4, game.Roll(6).Legal.Count);
        game.Move(wizard);

        game.AssertOnTrack(wizard, 0);
        Assert.Equal([new PawnLeftBase(wizard, new(PawnZone.Track, 0)), new EffectApplied(wizard, new(StatusEffects.ExtraRoll, 1, wizard)), new ExtraRollGranted(0)], game.Events);
        Assert.Equal((0, TurnPhase.BeforeRoll), (game.State.ActiveSeat, game.State.Phase));

        game.Roll(4).Move(wizard);
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Six_used_for_a_normal_move_gives_no_extra_roll()
    {
        var game = new Scenario();
        var wizard = game.Mine(Wizard);
        game.OnTrack(wizard, 5).Roll(6).Move(wizard);

        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Pawn_that_just_left_the_base_cannot_use_its_ability_until_the_next_turn()
    {
        var game = new Scenario();
        var trapper = game.Mine(Trapper);
        game.Roll(6).Move(trapper).Roll(4).Move(trapper);
        Assert.Equal(1, game.State.ActiveSeat);

        game.PassTurn();
        Assert.True(game.Can(new UseAbility(trapper, null)));
    }

    [Fact]
    public void Active_turn_ability_may_replace_the_extra_roll()
    {
        var game = new Scenario();
        var (wizard, trapper) = (game.Mine(Wizard), game.Mine(Trapper));
        game.OnTrack(wizard, 10).Roll(6).Move(trapper).Use(wizard, trapper);

        game.AssertOnTrack(trapper, 10);
        Assert.Equal(1, game.State.ActiveSeat);
    }

    [Fact]
    public void Oracle_repeats_a_roll_once()
    {
        var game = new Scenario().WithRerolls(1).Roll(2);
        Assert.Equal([new RerollDice(), new EndTurn()], game.Legal.Select(l => l.Action));

        game.Do(new RerollDice(), 6);
        Assert.Equal([new CommanderUsed(0, Commanders.Oracle), new DiceRolled(0, 6, true)], game.Events);
        Assert.False(game.Can(new RerollDice()));
        Assert.Equal(0, game.State.Seats[0].CommanderUsesLeft);

        game.Move(game.Mine(Wizard)).Roll(1);
        Assert.False(game.Can(new RerollDice()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(6)]
    public void Repeated_roll_never_gives_the_same_result(int rolled)
    {
        var results = Enumerable.Range(0, 5).Select(drawn =>
        {
            var game = new Scenario { Draws = _ => drawn }.WithRerolls(1).Roll(rolled).Do(new RerollDice(), rolled);
            return game.Events.OfType<DiceRolled>().Single().Value;
        });

        // Every other result once, so all have the same chance.
        Assert.Equal(Enumerable.Range(1, 6).Where(value => value != rolled), results);
    }

    [Fact]
    public void Second_result_is_final_even_with_uses_left()
    {
        var game = new Scenario().WithRerolls(2).Roll(2).Do(new RerollDice(), 6);
        Assert.False(game.Can(new RerollDice()));
        Assert.True(game.Move(game.Mine(Wizard)).Roll(1).Can(new RerollDice()));
    }

    [Fact]
    public void View_shows_both_players_the_same_board()
    {
        var game = new Scenario();
        var trapper = game.Mine(Trapper);
        game.OnTrack(trapper, 5).WithTrap(trapper, 5).Roll(2);

        var own = Rules.GetView(game.State, 0);
        var enemy = Rules.GetView(game.State, 1);

        Assert.Equal([new TrapState(trapper, 5)], enemy.Traps);
        Assert.Equal(2, enemy.Seats[0].Pawns[trapper.Slot].AbilityUsesLeft);
        Assert.Equal((0, 1), (own.ViewerSeat, enemy.ViewerSeat));
        Assert.Equal(own, enemy with { ViewerSeat = 0 });
        Assert.Equal((0, 2), (enemy.ActiveSeat, enemy.Roll));
        Assert.Null(Rules.GetView(game.Move(trapper).State, 1).Roll);
    }
}
