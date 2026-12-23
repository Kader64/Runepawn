using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities.Active;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Captures the first enemy that stops on it and disappears. Until then only its owner knows about it. Disappears also when the
/// pawn that placed it is captured or enters home.
/// </summary>
internal sealed class Trap : BoardObject
{
    /// <summary>One player has at most one trap on a tile.</summary>
    public static bool Exists(Play play, int seat, int trackIndex) =>
        play.State.Traps.Any(trap => trap.TrackIndex == trackIndex && trap.Owner.Seat == seat);

    public static void Place(Play play, PawnRef owner, int trackIndex)
    {
        play.State = play.State with { Traps = [.. play.State.Traps, new TrapState(owner, trackIndex)] };
        play.Emit(new TrapPlaced(owner, trackIndex), owner.Seat);
    }

    public override bool OnPawnEntered(Play play, PawnState pawn)
    {
        // An immune pawn leaves the trap hidden, so nothing may be announced here.
        if (play.IsImmune(pawn)) return false;

        var trap = play.State.Traps.FirstOrDefault(t => t.TrackIndex == pawn.Location.Index && t.Owner.Seat != pawn.Pawn.Seat);
        if (trap is null) return false;

        play.State = play.State with { Traps = [.. play.State.Traps.Where(t => t != trap)] };
        ReturnUse(play, play.Pawn(trap.Owner));
        play.Emit(new TrapTriggered(trap.Owner, trap.TrackIndex, pawn.Pawn));
        play.Capture(pawn.Pawn, trap.Owner, CaptureCause.Trap);
        return true;
    }

    public override void OnOwnerLeft(Play play, PawnRef owner)
    {
        foreach (var trap in play.State.Traps.Where(t => t.Owner == owner)) play.Emit(new TrapRemoved(owner, trap.TrackIndex), owner.Seat);
        play.State = play.State with { Traps = [.. play.State.Traps.Where(t => t.Owner != owner)] };
    }

    /// <summary>Only to a pawn with this ability of its own. A trap placed on a commander's order cost the pawn nothing.</summary>
    private static void ReturnUse(Play play, PawnState owner)
    {
        if (play.AbilityOf(owner).Active?.Effect is LayTrap) play.Update(owner with { AbilityUsesLeft = owner.AbilityUsesLeft + 1 });
    }
}
