using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities.Active;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Captures the first enemy that stops on it and disappears. Every player sees it. It disappears also when the
/// pawn that placed it is captured or enters home.
/// </summary>
internal sealed class Trap : BoardObject
{
    public override bool IsOn(Play play, int trackIndex, int seat) => play.State.Traps.Any(trap => trap.TrackIndex == trackIndex && trap.Owner.Seat == seat);

    public override void Remove(Play play, int trackIndex) => Remove(play, trap => trap.TrackIndex == trackIndex);

    public override void Place(Play play, PawnRef owner, int trackIndex)
    {
        play.State = play.State with { Traps = [.. play.State.Traps, new TrapState(owner, trackIndex)] };
        play.Emit(new TrapPlaced(owner, trackIndex));
    }

    public override bool WouldCapture(Play play, PawnState pawn, int trackIndex) => Against(play, pawn, trackIndex) is not null;

    public override bool OnPawnEntered(Play play, PawnState pawn)
    {
        if (Against(play, pawn, pawn.Location.Index) is not { } trap) return false;

        play.State = play.State with { Traps = [.. play.State.Traps.Where(t => t != trap)] };
        ReturnUse(play, play.Pawn(trap.Owner));
        play.Emit(new TrapTriggered(trap.Owner, trap.TrackIndex, pawn.Pawn));
        play.Capture(pawn.Pawn, trap.Owner, CaptureCause.Trap);
        return true;
    }

    public override void OnOwnerLeft(Play play, PawnRef owner) => Remove(play, trap => trap.Owner == owner);

    private static void Remove(Play play, Func<TrapState, bool> which)
    {
        foreach (var trap in play.State.Traps.Where(which)) play.Emit(new TrapRemoved(trap.Owner, trap.TrackIndex));
        play.State = play.State with { Traps = [.. play.State.Traps.Where(trap => !which(trap))] };
    }

    /// <summary>An immune or shielded pawn does not trigger a trap, which stays under it.</summary>
    private static TrapState? Against(Play play, PawnState pawn, int trackIndex) => play.IsImmune(pawn) || play.IsShielded(pawn)
        ? null
        : play.State.Traps.FirstOrDefault(trap => trap.TrackIndex == trackIndex && trap.Owner.Seat != pawn.Pawn.Seat);

    /// <summary>
    /// Only to a pawn with this ability of its own. A trap placed on a commander's order cost the pawn nothing. A potion may have given
    /// the use back already, so the limit is checked.
    /// </summary>
    private static void ReturnUse(Play play, PawnState owner)
    {
        if (play.AbilityOf(owner).Active?.Effect is LeaveOnTile { Thing: Trap } && owner.AbilityUsesLeft is { } left)
            play.Update(owner with { AbilityUsesLeft = Math.Min(left + 1, owner.AbilityUses ?? left + 1) });
    }
}
