using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Hits the enemy that the pawn sees. The recoil moves the pawn back first, then the enemy goes back and is stunned. Neither captures, and one that
/// has no free tile on its path to go to stays where it is. Both can end up in a trap or in fire.
/// </summary>
/// <param name="sightRange">How far the pawn sees, in tiles.</param>
/// <param name="pushSteps">Tiles that the enemy goes back.</param>
/// <param name="recoilSteps">Tiles that the pawn itself goes back.</param>
/// <param name="stunTurns">Turns that the enemy loses.</param>
internal sealed class FireCannon(int sightRange, int pushSteps, int recoilSteps, int stunTurns) : ActiveEffect
{
    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track && play.LookAhead(user, sightRange)?.Pawn.Pawn == target!.Pawn;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) =>
        play.CanStepBack(user, recoilSteps) ? play.Locate(user.Pawn.Seat, user.Steps!.Value - recoilSteps) : null;

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        StepBack(play, user, recoilSteps);
        // A Phoenix that a trap captured may already be back on its start tile, and the stun does not follow it there.
        if (!StepBack(play, target!, pushSteps)) play.AddEffect(target!.Pawn, new StatusEffect(StatusEffects.Stunned, stunTurns, user.Pawn));
    }

    /// <returns><c>true</c> when a trap or fire captured the pawn.</returns>
    private static bool StepBack(Play play, PawnState pawn, int steps)
    {
        if (!play.CanStepBack(pawn, steps)) return false;
        play.Walk(pawn.Pawn, pawn.Steps!.Value - steps);
        return play.EnterTile(pawn.Pawn);
    }
}
