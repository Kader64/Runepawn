using Runepawn.Client.MatchView.Hud;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>A match of four shown only on the panels, without the board.</summary>
internal static class FourPlayers
{
    /// <summary>The viewer first, then in the order of turns.</summary>
    private static readonly string[] Names = ["Raven Rider", "Mira", "Bot", "Bartek"];

    private static readonly PawnTypeId[][] Pawns =
    [
        [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Jester, PawnTypes.Assassin],
        [PawnTypes.Poisoner, PawnTypes.Trapper, PawnTypes.Wolf, PawnTypes.Siren],
        [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Trapper],
        [PawnTypes.Inferno, PawnTypes.Chivalry, PawnTypes.Siren, PawnTypes.Assassin],
    ];

    /// <param name="finished">Seats with all pawns home. The others have two.</param>
    public static void Show(MatchHud hud, int viewer, IReadOnlyList<int> finished)
    {
        var players = Enumerable.Range(0, Names.Length).Select(seat => (seat - viewer + Names.Length) % Names.Length).ToList();
        hud.ShowSeats([.. players.Select((player, seat) => Seat(seat, Names[player]))], viewer);
        var seats = players.Select((player, seat) => State(seat, Pawns[player], finished.Contains(seat))).ToList();
        hud.ShowState(new GameView(viewer, viewer, 20, TurnPhase.BeforeRoll, null, seats, [], finished), [], 0);
    }

    private static MatchSeat Seat(int seat, string name)
    {
        var isBot = name == "Bot";
        return new MatchSeat(seat, new PlayerSummary(PlayerId.New(), name), isBot ? SeatController.Bot : SeatController.Player, IsBot: isBot);
    }

    private static SeatState State(int seat, IReadOnlyList<PawnTypeId> pawns, bool finished) =>
        new(seat, Commanders.Oracle, 1, [.. pawns.Select((type, slot) => new PawnState(
            new PawnRef(seat, slot), type,
            new PawnLocation(finished || slot < 2 ? PawnZone.Home : PawnZone.StartBase, slot), null, null, false, []))]);
}
