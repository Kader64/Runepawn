using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.BoardObjects;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Leaves a thing on the pawn's tile, in place of what lies there. The same thing of the same player cannot be left twice, and nothing on a start tile.</summary>
internal sealed class LeaveOnTile(BoardObject thing) : ActiveEffect
{
    public BoardObject Thing => thing;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track
        && !play.IsStartTile(user.Location.Index)
        && !thing.IsOn(play, user.Location.Index, user.Pawn.Seat);

    public override void Apply(Play play, PawnState user, PawnState? target) => play.PutObject(thing, user.Pawn, user.Location.Index);
}
