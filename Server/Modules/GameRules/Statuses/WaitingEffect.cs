using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Statuses;

/// <summary>An effect of the whole player that works on the next pawn moved by a roll and is gone after it.</summary>
internal abstract class WaitingEffect
{
    /// <summary>The status that the pawn has only during this move. One that it already has does not add up with it.</summary>
    public virtual StatusEffectId? DuringMove => null;

    /// <summary>The status that the pawn gets with the move, before anything on the new tile works. <c>null</c> when there is none.</summary>
    public virtual StatusEffect? StatusFor(PawnRef pawn) => null;

    /// <summary>Called for the moved pawn, before anything on the new tile works.</summary>
    public virtual void Apply(Play play, PawnRef pawn)
    {
        if (StatusFor(pawn) is { } status) play.AddEffect(pawn, status);
    }
}

internal sealed class WorksDuringMove(StatusEffectId status) : WaitingEffect
{
    public override StatusEffectId? DuringMove => status;
}

/// <param name="turns">Rounds of the opponents that the shield lasts.</param>
internal sealed class ShieldMovedPawn(int turns) : WaitingEffect
{
    public override StatusEffect StatusFor(PawnRef pawn) => new(StatusEffects.Shield, turns, pawn) { FromNextTurn = true };
}

/// <summary>Ends the cooldown of the pawn's ability. It does nothing for a pawn without one.</summary>
internal sealed class RenewAbility : WaitingEffect
{
    public override void Apply(Play play, PawnRef pawn) => play.Update(play.Pawn(pawn) with { AbilityCooldownLeft = 0 });
}
