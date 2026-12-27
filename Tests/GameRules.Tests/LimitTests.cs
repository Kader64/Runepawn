using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

public sealed class UsesPerLifeTests
{
    [Theory]
    [InlineData("wizard", 2)]
    [InlineData("poisoner", 1)]
    [InlineData("trapper", 3)]
    [InlineData("assassin", 1)]
    public void Captured_pawn_gets_its_uses_back(string type, int uses)
    {
        var game = new Scenario();
        var (pawn, enemy) = (game.Mine(new PawnTypeId(type)), game.Theirs(Wizard));
        game.OnTrack(pawn, 24).OnTrack(enemy, 22).Set(game[pawn] with { AbilityUsesLeft = 0 }).TurnOf(1);
        Assert.Equal(0, game[pawn].AbilityUsesLeft);

        game.Roll(2).Move(enemy);

        game.AssertInBase(pawn);
        Assert.Equal(uses, game[pawn].AbilityUsesLeft);
    }

    [Fact]
    public void Uses_do_not_come_back_without_a_capture()
    {
        var game = new Scenario();
        var (poisoner, enemy) = (game.Mine(Poisoner), game.Theirs(Wizard));
        game.OnTrack(poisoner, 5).OnTrack(enemy, 32).Use(poisoner, enemy).Roll(6).Move(poisoner).Roll(1).Move(enemy);

        Assert.Equal((0, 0), (game.State.ActiveSeat, game[poisoner].AbilityUsesLeft));
    }

    [Fact]
    public void Poison_stays_when_its_poisoner_is_captured()
    {
        var game = new Scenario();
        var (poisoner, victim, enemy) = (game.Mine(Poisoner), game.Theirs(Wizard), game.Theirs(Trapper));
        game.OnTrack(poisoner, 24).OnTrack(victim, 37).WithPoison(victim, poisoner).OnTrack(enemy, 22).TurnOf(1).Roll(2).Move(enemy);

        Assert.Single(game[victim].Effects);
    }
}

/// <summary>The tests give a cooldown to the Wizard and the Oracle.</summary>
public sealed class CooldownTests
{
    private readonly Scenario _game = new([Wizard, Poisoner]);
    private PawnRef MyWizard => _game.Mine(Wizard);
    private PawnRef Ally => _game.Mine(Poisoner);
    private UseAbility Swap => new(MyWizard, Ally);

    public CooldownTests()
    {
        _game.OnTrack(MyWizard, 5).OnTrack(Ally, 10);
        _game.Set(_game[MyWizard] with { AbilityUses = null, AbilityUsesLeft = null, AbilityCooldownTurns = 2 });
    }

    [Fact]
    public void Ability_is_ready_again_after_the_given_number_of_turns()
    {
        _game.Do(Swap);
        Assert.Equal(2, _game[MyWizard].AbilityCooldownLeft);

        _game.PassTurn();
        Assert.Equal(1, _game[MyWizard].AbilityCooldownLeft);
        Assert.False(_game.Can(Swap));

        _game.Roll(1).Move(Ally).PassTurn();
        Assert.Equal(0, _game[MyWizard].AbilityCooldownLeft);
        Assert.True(_game.Can(Swap));
    }

    [Fact]
    public void Capture_ends_the_cooldown()
    {
        var enemy = _game.Theirs(Wizard);
        _game.Do(Swap).OnTrack(enemy, 8).Roll(2).Move(enemy);

        _game.AssertInBase(MyWizard);
        Assert.Equal((2, 0), (_game[MyWizard].AbilityCooldownTurns, _game[MyWizard].AbilityCooldownLeft));
    }

    [Theory]
    [InlineData(2, 5)]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    public void Cooldown_can_depend_on_the_number_of_players(int players, int turns)
    {
        var snowman = Characters.Pinned.Pawn(Snowman);
        snowman = snowman with { Ability = snowman.Ability with { CooldownTurns = new Dictionary<int, int> { [2] = 5, [3] = 4, [4] = 3 } } };
        var loadout = Characters.Pinned.Loadout(Wizard, Poisoner, Trapper) is var rest ? rest with { Pawns = [snowman, .. rest.Pawns] } : null!;
        var state = new GameRulesEngine(Scenario.Rulebook).CreateGame(new MatchSetup([.. Enumerable.Repeat(loadout, players)], 0)).State;
        Assert.All(state.Seats, seat => Assert.Equal(turns, seat.Pawns[0].AbilityCooldownTurns));
    }

    [Fact]
    public void Commander_can_have_a_cooldown_too()
    {
        _game.State = _game.State with
        {
            Seats = [.. _game.State.Seats.Select(seat => seat with { CommanderUsesLeft = null, CommanderCooldownTurns = 1 })],
        };
        _game.Roll(1).Do(new RerollDice(), 2);
        Assert.Equal(1, _game.State.Seats[0].CommanderCooldownLeft);

        _game.Move(Ally).Roll(1).Do(new EndTurn());
        Assert.True(_game.Roll(1).Can(new RerollDice()));
    }
}
