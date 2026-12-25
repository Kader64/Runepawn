using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Hud;

internal enum ResultLook
{
    Victory,
    /// <summary>All pawns are home, but not as the first.</summary>
    Place,
    Defeat,
}

/// <param name="Place"><c>null</c> in a match of two, where the title says it all.</param>
/// <param name="Note">How far the pawns still were from home, when that decided about the places.</param>
internal sealed record ResultLine(int Seat, int Homes, int? Place, string? Note);

/// <summary>How a match has ended for the viewer, in words.</summary>
/// <param name="PodiumSeat">Whose pawns stand on the podium.</param>
/// <param name="Rows">From the top to the bottom.</param>
internal sealed record ResultSummary(ResultLook Look, string TitleKey, string Text, int PodiumSeat, IReadOnlyList<ResultLine> Rows)
{
    /// <param name="places">All seats, from the first place to the last.</param>
    /// <param name="botPlayed">The bot was playing for the viewer at the end.</param>
    public static ResultSummary Of(
        ILocalizer localizer, GameView view, IReadOnlyList<int> places, MatchEndReason reason, bool botPlayed, Func<int, string> nameOf)
    {
        var viewer = view.ViewerSeat;
        var duel = places.Count == 2;
        var place = PlaceOf(places, viewer);
        var look = place == 1 ? ResultLook.Victory : place == places.Count ? ResultLook.Defeat : ResultLook.Place;
        var winner = nameOf(places[0]);
        // A player who left is last, so the match can end while the player before them still has pawns on the way.
        var text = botPlayed ? localizer.Translate("matchview.result.away_text")
            : look != ResultLook.Defeat && Homes(view, viewer) == Board.PawnsPerPlayer ? localizer.Translate("matchview.result.won_text")
            : reason == MatchEndReason.RoundLimit ? look == ResultLook.Victory
                ? localizer.Translate("matchview.result.limit_won_text")
                : localizer.Translate("matchview.result.limit_text", winner)
            : look != ResultLook.Defeat && reason == MatchEndReason.PlayersLeft ? localizer.Translate("matchview.result.won_left_text")
            : duel || look != ResultLook.Defeat ? localizer.Translate("matchview.result.lost_text", winner)
            : localizer.Translate("matchview.result.lost_place_text", localizer.Translate($"matchview.place.{place}"), winner);
        var title = look switch
        {
            ResultLook.Victory => "matchview.result.won",
            ResultLook.Defeat => "matchview.result.lost",
            _ => $"matchview.place.{place}",
        };
        // Two players keep their order, so the own row is always in the same place.
        var rows = duel ? [viewer, 1 - viewer] : places;
        return new ResultSummary(
            look, title, text,
            // The player's own pawns, unless somebody else took the podium from them.
            look == ResultLook.Defeat ? places[0] : viewer,
            [.. rows.Select(seat => new ResultLine(
                seat, Homes(view, seat), duel ? null : PlaceOf(places, seat), reason == MatchEndReason.RoundLimit ? TilesLeft(localizer, view, seat) : null))]);
    }

    /// <summary>From 1. Zero when the seat is not on the list.</summary>
    public static int PlaceOf(IReadOnlyList<int> places, int seat) => places.ToList().IndexOf(seat) + 1;

    private static int Homes(GameView view, int seat) =>
        view.Seats.First(s => s.Seat == seat).Pawns.Count(p => p.Location.Zone == PawnZone.Home);

    /// <summary>How far the pawns of a player still are from home, which decides between players with the same number of pawns there.</summary>
    private static string? TilesLeft(ILocalizer localizer, GameView view, int seat)
    {
        // A pawn in the start base also has to come out.
        var tiles = view.Seats.First(s => s.Seat == seat).Pawns.Sum(p => Board.HomeSteps - (p.Steps ?? -1));
        return tiles == 0 ? null : localizer.Translate(Plurals.Key("matchview.result.tiles", tiles), tiles);
    }
}
