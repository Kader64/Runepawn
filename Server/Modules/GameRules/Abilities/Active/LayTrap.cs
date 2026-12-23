using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.BoardObjects;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Leaves a hidden <see cref="Trap"/> on the pawn's tile.</summary>
internal sealed class LayTrap : ActiveEffect
{
    public override bool IsHidden => true;

    /// <summary>Only the player's own trap blocks the tile. Refusing because of an enemy trap would reveal it.</summary>
    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track
        && !Track.IsStartTile(user.Location.Index)
        && !Trap.Exists(play, user.Pawn.Seat, user.Location.Index);

    public override void Apply(Play play, PawnState user, PawnState? target) => Trap.Place(play, user.Pawn, user.Location.Index);
}
