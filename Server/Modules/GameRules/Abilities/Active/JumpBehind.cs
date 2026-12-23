using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>When the target sees the pawn, the pawn jumps to the free tile directly behind the target. Captures nobody.</summary>
/// <param name="sightRange">How far the target sees, in tiles.</param>
internal sealed class JumpBehind(int sightRange) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) => StepsBehind(play, user, target!) is not null;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) =>
        Track.Locate(user.Pawn.Seat, StepsBehind(play, user, target!)!.Value);

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        var to = play.Place(user.Pawn, StepsBehind(play, user, target!)!.Value);
        play.Emit(new PawnTeleported(user.Pawn, user.Location, to));
        play.TriggerTrap(user.Pawn);
    }

    private int? StepsBehind(Play play, PawnState user, PawnState target)
    {
        if (user.Location.Zone != PawnZone.Track) return null;
        if (play.LookAhead(target, sightRange) is not { } sight || sight.Pawn.Pawn != user.Pawn) return null;
        if (play.PawnOnTrack(Track.Offset(target.Location.Index, -1)) is not null) return null;

        // The tile before the pawn's own start tile is not on its path.
        var steps = user.Steps!.Value - sight.Distance - 1;
        return steps >= 0 ? steps : null;
    }
}
