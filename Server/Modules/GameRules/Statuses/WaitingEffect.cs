using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Statuses;

/// <summary>An effect of the whole player that works on the next pawn moved by a roll and is gone after it.</summary>
internal abstract class WaitingEffect
{
    /// <summary>Tiles added to the move. The player cannot skip them, but they are not added when the pawn would overshoot home.</summary>
    public virtual int BonusSteps => 0;

    /// <summary>The status that the pawn gets with the move, before anything on the new tile works. <c>null</c> when there is none.</summary>
    public virtual StatusEffect? StatusFor(PawnRef pawn) => null;

    /// <summary>Called for the moved pawn, before anything on the new tile works.</summary>
    public virtual void Apply(Play play, PawnRef pawn)
    {
        if (StatusFor(pawn) is { } status) play.AddEffect(pawn, status);
    }
}

internal sealed class LongerMove(int steps) : WaitingEffect
{
    public override int BonusSteps => steps;
}

/// <param name="turns">Rounds of the opponents that the shield lasts.</param>
internal sealed class ShieldMovedPawn(int turns) : WaitingEffect
{
    // The turn of the move itself also counts at its end.
    public override StatusEffect StatusFor(PawnRef pawn) => new(StatusEffects.Shield, turns + 1, pawn);
}

/// <summary>Gives back one use of the pawn's ability and ends its cooldown.</summary>
internal sealed class RenewAbility : WaitingEffect
{
    public override void Apply(Play play, PawnRef pawn)
    {
        var state = play.Pawn(pawn);
        play.Update(state with
        {
            AbilityUsesLeft = state.AbilityUses is { } all ? Math.Min(all, state.AbilityUsesLeft!.Value + 1) : null,
            AbilityCooldownLeft = 0,
        });
    }
}
