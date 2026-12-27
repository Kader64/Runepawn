using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Rules shared by all effects, and the extra roll of a pawn that leaves the start base.</summary>
public sealed class EffectTests
{
    private readonly Scenario _game = new();
    private PawnRef Other => _game.Mine(Poisoner);
    private PawnRef Ally => _game.Mine(Wizard);

    /// <summary>A potion gives a shield for 1 turn that starts with the next one, so for 2 ends of a turn.</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(null, null)]
    public void Of_two_same_effects_the_longer_one_stays(int? had, int? left)
    {
        _game.OnTrack(Other, 22).OnTrack(Ally, 5).Set(_game[Ally] with { Effects = [new(StatusEffects.Shield, had, Ally)] });
        _game.State = _game.State with { Seats = [_game.State.Seats[0] with { WaitingEffects = [StatusEffects.Shield] }, .. _game.State.Seats.Skip(1)] };
        _game.Roll(3).Move(Ally);
        // The turn has ended: the new shield has not counted it, and an old one has.
        Assert.Equal(1, _game.State.ActiveSeat);
        Assert.Equal(left, Assert.Single(_game[Ally].Effects).TurnsLeft);
        Assert.Equal(had is 1 or 2, _game.Events.OfType<EffectApplied>().Any());
    }

    [Theory]
    [InlineData(2, 6, 2)]
    [InlineData(6, 2, 2)]
    [InlineData(null, 6, 6)]
    public void Of_two_poisons_the_shorter_one_stays(int? had, int? added, int? left)
    {
        _game.OnTrack(Ally, 5).Set(_game[Ally] with { Effects = [new(StatusEffects.Poison, had, _game.Theirs(Poisoner))] });
        var play = new Play(_game.State, Characters.Pinned.Rulebook);
        play.AddEffect(Ally, new(StatusEffects.Poison, added, _game.Theirs(Poisoner)));
        Assert.Equal(left, Assert.Single(play.Pawn(Ally).Effects).TurnsLeft);
    }

    [Fact]
    public void Extra_roll_for_leaving_the_base_is_for_any_pawn_and_not_an_effect()
    {
        _game.OnTrack(Other, 22).Roll(6).Move(Ally);
        Assert.Empty(_game[Ally].Effects);
        Assert.Null(_game.State.RollOnlyFor);

        _game.Roll(2);
        Assert.True(_game.Can(new MovePawn(Other)));
        _game.Move(Ally);
        Assert.Empty(_game.Events.OfType<ExtraRollGranted>());
        Assert.Equal(1, _game.State.ActiveSeat);
    }

    // Effects that count moves

    [Fact]
    public void Slowed_pawn_goes_one_tile_less_and_only_once()
    {
        Slow(1).Roll(4).Move(Ally);

        _game.AssertOnTrack(Ally, 8);
        Assert.Equal(3, _game.Single<PawnMoved>().Steps);
        Assert.Empty(_game[Ally].Effects);
    }

    [Fact]
    public void Slowed_pawn_cannot_move_after_a_1_and_stays_slowed()
    {
        Slow(1).OnTrack(Other, 22).Roll(1);
        Assert.False(_game.Can(new MovePawn(Ally)));

        _game.Move(Other);
        Assert.Equal(1, _game.State.ActiveSeat);
        Assert.Equal(1, Assert.Single(_game[Ally].Effects).TurnsLeft);
    }

    [Fact]
    public void Speed_makes_up_for_slowness_and_does_not_add_up_with_itself()
    {
        // Speed is 2 tiles here.
        Slow(2).Set(_game[Ally] with { Effects = [.. _game[Ally].Effects, new(StatusEffects.Speed, 1, Ally)] });
        _game.State = _game.State with { Seats = [_game.State.Seats[0] with { WaitingEffects = [StatusEffects.Speed] }, .. _game.State.Seats.Skip(1)] };
        _game.Roll(1).Move(Ally);

        _game.AssertOnTrack(Ally, 7);
        Assert.Equal(new StatusEffect(StatusEffects.Slowed, 1, Ally), Assert.Single(_game[Ally].Effects));
    }

    private Scenario Slow(int moves) => _game.OnTrack(Ally, 5).Set(_game[Ally] with { Effects = [new(StatusEffects.Slowed, moves, Ally)] });
}
