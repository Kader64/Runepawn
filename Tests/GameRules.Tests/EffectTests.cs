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
        _game.OnTrack(Other, 30).OnTrack(Ally, 5).Set(_game[Ally] with { Effects = [new(StatusEffects.Shield, had, Ally)] });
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
    public void Extra_roll_for_leaving_the_base_is_seen_until_it_is_rolled()
    {
        _game.OnTrack(Other, 30).Roll(6).Move(Ally);
        Assert.Equal([new StatusEffect(StatusEffects.ExtraRoll, 1, Ally)], _game[Ally].Effects);
        Assert.Null(_game.State.RollOnlyFor);

        _game.Roll(2);
        Assert.Empty(_game[Ally].Effects);
        _game.Move(Ally);
        Assert.Empty(_game.Events.OfType<ExtraRollGranted>());
        Assert.Equal(1, _game.State.ActiveSeat);
    }
}
