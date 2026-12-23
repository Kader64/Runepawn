using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Leaves a hidden trap on the pawn's tile. <see cref="Play.TriggerTrap"/> handles an enemy that enters it.</summary>
internal sealed class LayTrap : ActiveEffect
{
    public override bool IsHidden => true;

    /// <summary>Only the player's own trap blocks the tile. Refusing because of an enemy trap would reveal it.</summary>
    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        user.Location.Zone == PawnZone.Track
        && !Track.IsStartTile(user.Location.Index)
        && !play.State.Traps.Any(trap => trap.TrackIndex == user.Location.Index && trap.Owner.Seat == user.Pawn.Seat);

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.State = play.State with { Traps = [.. play.State.Traps, new TrapState(user.Pawn, user.Location.Index)] };
        play.Emit(new TrapPlaced(user.Pawn, user.Location.Index), user.Pawn.Seat);
    }
}
