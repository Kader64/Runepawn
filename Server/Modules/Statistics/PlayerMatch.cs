using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Statistics;

/// <summary>One match of one player, as it counts in the statistics.</summary>
/// <param name="Place">From 1. A player who forfeited is last, whatever the bot did for them. <c>null</c> when it is not known.</param>
/// <param name="Rounds">Not shown to the player, only to judge how long matches take. <c>null</c> in an old match, like the last three.</param>
/// <param name="Commander"><c>null</c> in an old match, whose loadout was not saved.</param>
/// <param name="Points">Only when read from the database, where they are kept separately.</param>
internal sealed record PlayerMatch(
    PlayerId Player, MatchId Match, GameMode Mode, int Bots, int? Place, DateTimeOffset StartedAt, DateTimeOffset EndedAt,
    int? Rounds = null, CommanderId? Commander = null, IReadOnlyList<PawnTypeId>? Pawns = null,
    int Captured = 0, int Lost = 0, int Home = 0, int? Points = null)
{
    public bool IsWon => Place == 1;
    /// <summary>Against opponents found by the search. Only these count for the pawns on the board and the favorites.</summary>
    public bool IsAgainstPlayers => Mode is GameMode.Duel1v1 or GameMode.FourPlayers;

    /// <returns>Nothing for an aborted match.</returns>
    public static IReadOnlyList<PlayerMatch> From(MatchCompleted match) => match.Reason == MatchEndReason.Aborted ? [] :
    [
        .. match.Results.Select(result => new PlayerMatch(
            result.Player, match.Match, match.Mode, match.Places.Count - match.Players.Count,
            match.Forfeited.Contains(result.Player) ? match.Places.Count : PlaceOf(result.Player, match.Places),
            match.StartedAt, match.EndedAt, match.Rounds, result.Commander, result.Pawns, result.Captured, result.Lost, result.Home)),
    ];

    public static IReadOnlyList<PlayerMatch> From(SavedMatch match) =>
    [
        .. match.Players.Select(player => new PlayerMatch(
            player, match.Match, match.Mode, Math.Max(0, match.Places.Count - match.Players.Count),
            match.Places.Count > 0 ? PlaceOf(player, match.Places)
                : match.Winner == player ? 1
                // Without places only the loser of a duel is certain.
                : match.Mode == GameMode.Duel1v1 ? 2 : null,
            match.StartedAt, match.EndedAt)),
    ];

    private static int PlaceOf(PlayerId player, IReadOnlyList<PlayerId?> places) => places.ToList().IndexOf(player) + 1;
}
