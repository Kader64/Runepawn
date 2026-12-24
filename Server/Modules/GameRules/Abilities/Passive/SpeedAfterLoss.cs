using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>When an enemy captures another pawn of the player, the next pawn that the player moves gets speed.</summary>
/// <param name="ability">Announced to the players when it works.</param>
internal sealed class SpeedAfterLoss(AbilityId ability) : PassivePart
{
    public override void OnPawnCaptured(Play play, PawnState pawn, PawnRef captured, PawnRef capturedBy)
    {
        if (captured.Seat != pawn.Pawn.Seat || capturedBy.Seat == pawn.Pawn.Seat) return;
        // Speed does not add up, so a second loss before the move would change nothing.
        if (play.State.Seats[pawn.Pawn.Seat].WaitingEffects.Contains(StatusEffects.Speed)) return;

        play.Emit(new AbilityUsed(pawn.Pawn, ability, null));
        play.AddWaitingEffect(StatusEffects.Speed, pawn.Pawn);
    }
}
