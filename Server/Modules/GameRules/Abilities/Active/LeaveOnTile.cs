using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.BoardObjects;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Leaves a thing on the pawn's tile. A tile has room for one, and a start tile for none.</summary>
internal sealed class LeaveOnTile(BoardObject thing) : ActiveEffect
{
    public BoardObject Thing => thing;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track
        && !play.IsStartTile(user.Location.Index)
        && !play.HasObject(user.Location.Index);

    public override void Apply(Play play, PawnState user, PawnState? target) => thing.Place(play, user.Pawn, user.Location.Index);
}
