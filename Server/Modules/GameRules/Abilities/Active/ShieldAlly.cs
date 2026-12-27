using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Gives a shield to the target. A pawn whose shield already lasts as long cannot be aimed at.</summary>
/// <param name="turns">Rounds of the opponents that the shield lasts.</param>
internal sealed class ShieldAlly(int turns) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) => play.IsStrongerThanNow(target!.Pawn, ShieldFrom(user));

    public override void Apply(Play play, PawnState user, PawnState? target) => play.AddEffect(target!.Pawn, ShieldFrom(user));

    /// <summary>The turn in which it is given does not count.</summary>
    private StatusEffect ShieldFrom(PawnState user) => new(StatusEffects.Shield, turns, user.Pawn) { FromNextTurn = true };
}
