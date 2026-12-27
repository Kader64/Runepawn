using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Hits the enemy that the pawn sees, which goes back and is stunned. It is not captured, and stays where it is without a free tile on its path to
/// go to. It can end up in a trap or in fire.
/// </summary>
/// <param name="sightRange">How far the pawn sees, in tiles.</param>
/// <param name="pushSteps">Tiles that the enemy goes back.</param>
/// <param name="stunTurns">Turns that the enemy loses.</param>
internal sealed class FireCannon(int sightRange, int pushSteps, int stunTurns) : ActiveEffect
{
    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track && play.LookAhead(user, sightRange)?.Pawn.Pawn == target!.Pawn;

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        if (play.CanStepBack(target!, pushSteps))
        {
            play.Walk(target!.Pawn, target.Steps!.Value - pushSteps);
            // A Phoenix that a trap captured may already be back on its start tile, and the stun does not follow it there.
            if (play.EnterTile(target.Pawn)) return;
        }
        play.AddEffect(target!.Pawn, new StatusEffect(StatusEffects.Stunned, stunTurns, user.Pawn));
    }
}
