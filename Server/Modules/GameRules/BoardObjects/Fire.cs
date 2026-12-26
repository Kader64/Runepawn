using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Captures every enemy that stops on it and keeps burning. Every player sees it. It goes out also
/// when the pawn that lit it is captured or enters home.
/// </summary>
/// <param name="ability">Announced to the players when it captures someone.</param>
/// <param name="turnsByPlayers">Turns of the owner's player until it goes out, so every opponent has as many turns with it. For each number of players.</param>
internal sealed class Fire(AbilityId ability, IReadOnlyDictionary<int, int> turnsByPlayers) : BoardObject
{
    public override bool IsOn(Play play, int trackIndex, int seat) => play.State.Fires.Any(fire => fire.TrackIndex == trackIndex && fire.Owner.Seat == seat);

    public override void Remove(Play play, int trackIndex) => Remove(play, fire => fire.TrackIndex == trackIndex);

    public override void Place(Play play, PawnRef owner, int trackIndex)
    {
        play.State = play.State with { Fires = [.. play.State.Fires, new FireState(owner, trackIndex, turnsByPlayers[play.State.Seats.Count])] };
        play.Emit(new FirePlaced(owner, trackIndex));
    }

    public override bool WouldCapture(Play play, PawnState pawn, int trackIndex) => Against(play, pawn, trackIndex) is not null;

    public override bool OnPawnEntered(Play play, PawnState pawn)
    {
        if (Against(play, pawn, pawn.Location.Index) is not { } fire) return false;

        play.Emit(new AbilityUsed(fire.Owner, ability, pawn.Pawn));
        play.Capture(pawn.Pawn, fire.Owner, CaptureCause.Fire);
        return true;
    }

    public override void OnTurnStarted(Play play)
    {
        play.State = play.State with
        {
            Fires = [.. play.State.Fires.Select(fire => fire.Owner.Seat == play.State.ActiveSeat ? fire with { TurnsLeft = fire.TurnsLeft - 1 } : fire)],
        };
        Remove(play, fire => fire.TurnsLeft <= 0);
    }

    public override void OnOwnerLeft(Play play, PawnRef owner) => Remove(play, fire => fire.Owner == owner);

    /// <summary>An immune or shielded pawn may stop in the fire.</summary>
    private static FireState? Against(Play play, PawnState pawn, int trackIndex) => play.IsImmune(pawn) || play.IsShielded(pawn)
        ? null
        : play.State.Fires.FirstOrDefault(fire => fire.TrackIndex == trackIndex && fire.Owner.Seat != pawn.Pawn.Seat);

    private static void Remove(Play play, Func<FireState, bool> which)
    {
        foreach (var fire in play.State.Fires.Where(which)) play.Emit(new FireRemoved(fire.Owner, fire.TrackIndex));
        play.State = play.State with { Fires = [.. play.State.Fires.Where(fire => !which(fire))] };
    }
}
