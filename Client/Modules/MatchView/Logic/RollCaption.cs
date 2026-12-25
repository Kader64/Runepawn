using System.Globalization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>What is added to the value of the die, so the player does not have to count why a pawn goes further.</summary>
internal static class RollCaption
{
    /// <returns>E.g. <c>4 × 2 + 2</c>, or an empty text when the die says everything.</returns>
    public static string Of(GameView view, IReadOnlyList<LegalAction> actions)
    {
        if (view.Roll is not { } roll) return "";
        var times = RoundInfo.Of(view).IsDouble ? 2 : 1;
        var bonus = Bonus(view, actions, roll * times);
        if (times == 1 && bonus == 0) return "";
        var number = CultureInfo.InvariantCulture;
        return roll.ToString(number) + (times > 1 ? $" × {times}" : "") + (bonus > 0 ? $" + {bonus.ToString(number)}" : "");
    }

    /// <summary>The server does not send the steps of a waiting speed, but its moves already have them.</summary>
    private static int Bonus(GameView view, IReadOnlyList<LegalAction> actions, int steps)
    {
        var seat = view.Seats.First(s => s.Seat == view.ViewerSeat);
        if (!seat.WaitingEffects.Contains(StatusEffects.Speed)) return 0;
        var layout = new BoardLayout(view.ViewerSeat, view.Seats.Count);
        return actions
            .Where(a => a is { Action: MovePawn, Destination: not null })
            .Select(a => layout.Steps(seat.Seat, a.Destination!.Value) - seat.Pawns.First(p => p.Pawn == ((MovePawn)a.Action).Pawn).Steps - steps)
            .OfType<int>().Where(more => more > 0)
            // A pawn with its own bonus goes even further than the others.
            .DefaultIfEmpty(0).Min();
    }
}
