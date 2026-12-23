using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Runs along the track to the next corner. The first enemy on the way is captured and stops the charge; without one the pawn is
/// stunned at the corner. Allies, immune pawns and enemies on a start tile are jumped over. The pawn does not turn into its home
/// lane: its last track tile works like a corner.
/// </summary>
/// <param name="stunTurns">The owner's next turns that the pawn loses.</param>
internal sealed class ChargeForward(int stunTurns) : ActiveEffect
{
    private sealed record Route(int Steps, PawnRef? Victim);

    /// <summary>The charge is not possible when a pawn that it cannot capture stands on the corner.</summary>
    public override bool CanApply(Play play, PawnState user, PawnState? target) => Plan(play, user) is not null;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) =>
        Track.Locate(user.Pawn.Seat, Plan(play, user)!.Steps);

    public override IReadOnlyList<PawnRef> Captures(Play play, PawnState user, PawnState? target) =>
        Plan(play, user)!.Victim is { } victim ? [victim] : [];

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        var route = Plan(play, user)!;
        play.Walk(user.Pawn, route.Steps);
        // The trap works first, as in a move by a roll.
        if (play.TriggerTrap(user.Pawn)) return;

        if (route.Victim is { } victim) play.Capture(victim, user.Pawn, CaptureCause.Charge);
        // The charge uses the current turn, whose end already counts.
        else play.AddEffect(user.Pawn, new StatusEffect(StatusEffects.Stunned, stunTurns + 1, user.Pawn));
    }

    private static Route? Plan(Play play, PawnState user)
    {
        if (user.Location.Zone != PawnZone.Track) return null;

        for (var steps = user.Steps!.Value + 1; steps < Board.TrackTilesPerPawn; steps++)
        {
            var tile = Track.Locate(user.Pawn.Seat, steps).Index;
            var occupant = play.PawnOnTrack(tile);
            if (occupant is not null && occupant.Pawn.Seat != user.Pawn.Seat && !play.IsImmune(occupant) && !Track.IsStartTile(tile))
                return new Route(steps, occupant.Pawn);
            if (Board.TrackCorners.Contains(tile) || steps == Board.TrackTilesPerPawn - 1)
                return occupant is null ? new Route(steps, null) : null;
        }
        return null;
    }
}
