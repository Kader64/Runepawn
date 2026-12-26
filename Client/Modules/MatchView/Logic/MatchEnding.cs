using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Logic;

internal enum ResultLook
{
    Victory,
    /// <summary>All pawns are home, but not as the first.</summary>
    Place,
    Defeat,
}

/// <summary>The short scene on the board between the last move and the result.</summary>
/// <param name="Place">Of the viewer, from 1.</param>
/// <param name="Seat">Whose home it shows: the viewer's own one, and after a defeat the winner's.</param>
/// <param name="IsTimeUp">The last round is over, which is said first.</param>
internal sealed record MatchEnding(ResultLook Look, int Place, int Seat, bool IsTimeUp)
{
    /// <returns><c>null</c> when there is nothing to look at: the match was aborted, or it ended before that player had a pawn in home.</returns>
    public static MatchEnding? Of(GameView view, IReadOnlyList<int> places, MatchEndReason reason)
    {
        if (places.Count == 0) return null;
        var look = LookOf(places, view.ViewerSeat);
        var seat = look == ResultLook.Defeat ? places[0] : view.ViewerSeat;
        return view.Seats.Any(s => s.Seat == seat && s.Pawns.Any(p => p.Location.Zone == PawnZone.Home))
            ? new MatchEnding(look, PlaceOf(places, view.ViewerSeat), seat, reason == MatchEndReason.RoundLimit)
            : null;
    }

    /// <param name="places">All seats, from the first place to the last.</param>
    public static ResultLook LookOf(IReadOnlyList<int> places, int viewer)
    {
        var place = PlaceOf(places, viewer);
        return place == 1 ? ResultLook.Victory : place == places.Count ? ResultLook.Defeat : ResultLook.Place;
    }

    /// <summary>From 1. Zero when the seat is not on the list.</summary>
    public static int PlaceOf(IReadOnlyList<int> places, int seat) => places.ToList().IndexOf(seat) + 1;
}
