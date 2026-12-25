using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Runs along the track to the nearest pawn or the next corner. An enemy is captured. The pawn stops right before an ally, an
/// immune or a shielded pawn. At a corner it is stunned. It does not turn into its home lane: its last track tile works like a corner.
/// </summary>
/// <param name="stunTurns">The owner's next turns that the pawn loses.</param>
internal sealed class ChargeForward(int stunTurns) : ActiveEffect
{
    private sealed record Route(int Steps, PawnRef? Victim, bool HitsCorner);

    /// <summary>The charge is not possible when a pawn that it cannot capture stands directly ahead.</summary>
    public override bool CanApply(Play play, PawnState user, PawnState? target) => Plan(play, user) is not null;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) =>
        play.Locate(user.Pawn.Seat, Plan(play, user)!.Steps);

    public override IReadOnlyList<PawnRef> Captures(Play play, PawnState user, PawnState? target) =>
        Plan(play, user)!.Victim is { } victim ? [victim] : [];

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        var route = Plan(play, user)!;
        play.Walk(user.Pawn, route.Steps);
        // The trap works first, as in a move by a roll.
        if (play.EnterTile(user.Pawn)) return;

        if (route.Victim is { } victim) play.Capture(victim, user.Pawn, CaptureCause.Charge);
        // The charge uses the current turn, so the stun counts from the next one.
        else if (route.HitsCorner) play.AddEffect(user.Pawn, new StatusEffect(StatusEffects.Stunned, stunTurns, user.Pawn) { FromNextTurn = true });
    }

    private static Route? Plan(Play play, PawnState user)
    {
        if (user.Location.Zone != PawnZone.Track) return null;

        for (var steps = user.Steps!.Value + 1; steps < Board.TrackTilesPerPawn; steps++)
        {
            var tile = play.Locate(user.Pawn.Seat, steps).Index;
            if (play.PawnOnTrack(tile) is { } occupant)
            {
                if (occupant.Pawn.Seat != user.Pawn.Seat && !play.IsImmune(occupant) && !play.IsShielded(occupant)) return new Route(steps, occupant.Pawn, false);
                return steps - 1 > user.Steps ? new Route(steps - 1, null, false) : null;
            }
            if (Board.TrackCorners.Contains(tile) || steps == Board.TrackTilesPerPawn - 1) return new Route(steps, null, true);
        }
        return null;
    }
}
