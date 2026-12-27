using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>When the target sees the pawn, the pawn jumps to the free tile directly behind the target and slows it. Captures nobody. An immune target is not slowed.</summary>
/// <param name="sightRange">How far the target sees, in tiles.</param>
/// <param name="slowMoves">Next moves of the target that are shorter.</param>
internal sealed class JumpBehind(int sightRange, int slowMoves) : ActiveEffect
{
    public override bool CanApply(Play play, PawnState user, PawnState? target) => StepsBehind(play, user, target!) is not null;

    public override PawnLocation? Destination(Play play, PawnState user, PawnState? target) =>
        play.Locate(user.Pawn.Seat, StepsBehind(play, user, target!)!.Value);

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.RememberTile(user.Pawn);
        var to = play.Place(user.Pawn, StepsBehind(play, user, target!)!.Value);
        play.Emit(new PawnTeleported(user.Pawn, user.Location, to));
        if (!play.IsImmune(target!)) play.AddEffect(target!.Pawn, new StatusEffect(StatusEffects.Slowed, slowMoves, user.Pawn));
        play.EnterTile(user.Pawn);
    }

    private int? StepsBehind(Play play, PawnState user, PawnState target)
    {
        if (play.LookAhead(target, sightRange) is not { } sight || sight.Pawn.Pawn != user.Pawn) return null;
        if (play.PawnOnTrack(Track.Offset(target.Location.Index, -1)) is not null) return null;

        // The tile before the pawn's own start tile is not on its path.
        var steps = user.Steps!.Value - sight.Distance - 1;
        return steps >= 0 ? steps : null;
    }
}
