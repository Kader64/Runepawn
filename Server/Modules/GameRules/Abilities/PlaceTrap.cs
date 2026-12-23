using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Trapper: leaves a hidden trap on its tile. <see cref="Play.TriggerTrap"/> handles an enemy that enters it.</summary>
internal sealed class PlaceTrap : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.PlaceTrap;
    public override AbilityKind Kind => AbilityKind.Active;
    public override bool IsHidden => true;

    public override IEnumerable<AbilityOption> GetOptions(Play play, PawnState pawn)
    {
        var tile = pawn.Location;
        if (tile.Zone != PawnZone.Track || Track.IsStartTile(tile.Index)) yield break;
        // Only the player's own trap blocks the tile. Refusing because of an enemy trap would reveal it.
        if (play.State.Traps.Any(trap => trap.TrackIndex == tile.Index && trap.Owner.Seat == pawn.Pawn.Seat)) yield break;
        yield return new AbilityOption(null, null);
    }

    public override void Use(Play play, PawnState pawn, PawnRef? target)
    {
        play.State = play.State with { Traps = [.. play.State.Traps, new TrapState(pawn.Pawn, pawn.Location.Index)] };
        play.Emit(new TrapPlaced(pawn.Pawn, pawn.Location.Index), pawn.Pawn.Seat);
    }
}
