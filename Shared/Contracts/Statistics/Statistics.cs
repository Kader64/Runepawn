using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Statistics;

/// <summary>What a player has achieved in one mode. A match the player left counts as lost.</summary>
/// <param name="Won">Only first places.</param>
/// <param name="Streak">Wins in a row up to the last match.</param>
/// <param name="Places">How many times the player took each place, from the first. Empty in the other modes than <see cref="GameMode.FourPlayers"/>.</param>
public sealed record ModeStatistics(GameMode Mode, int Played, int Won, int Streak, int BestStreak, IReadOnlyList<int> Places);

/// <summary>Pawns in matches against other players.</summary>
/// <param name="Captured">Enemy pawns captured by the player.</param>
/// <param name="Lost">How many times the player's pawns were captured.</param>
/// <param name="Home">Pawns brought home.</param>
public sealed record BoardStatistics(int Captured, int Lost, int Home);

public sealed record FavoritePawn(PawnTypeId Pawn, int Matches, int WinPercent);

public sealed record FavoriteCommander(CommanderId Commander, int Matches);

/// <param name="Place">From 1, <c>null</c> when only the winner of an old match is known.</param>
/// <param name="Bots">Number of bots from the start.</param>
/// <param name="Points">Points for the level, <c>null</c> when they are not known or the player left.</param>
public sealed record PlayedMatch(GameMode Mode, int Bots, int? Place, int DurationSeconds, DateTimeOffset EndedAt, int? Points);

/// <param name="Modes">One for every <see cref="GameMode"/>, also without a match.</param>
/// <param name="MostPlayedPawn">In matches against other players, like the next two. <c>null</c> before the first one.</param>
/// <param name="BestPawn">The highest percent of wins among the pawns with enough matches, <c>null</c> when there is none.</param>
/// <param name="Recent">The last matches of all modes, the newest first.</param>
public sealed record StatisticsResponse(
    IReadOnlyList<ModeStatistics> Modes,
    BoardStatistics Board,
    FavoritePawn? MostPlayedPawn,
    FavoritePawn? BestPawn,
    FavoriteCommander? MostPlayedCommander,
    IReadOnlyList<PlayedMatch> Recent) : Message;

/// <summary>Implemented by Statistics, called by Host.</summary>
public interface IStatisticsService
{
    Task<Result<StatisticsResponse>> GetStatisticsAsync(PlayerId player, CancellationToken cancellationToken = default);
}
