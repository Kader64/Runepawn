using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Server.Statistics;

/// <summary>Counts everything the profile shows from the matches of one player.</summary>
internal static class Calculation
{
    /// <summary>With fewer matches one lucky win would make a pawn the best.</summary>
    public const int MatchesForBestPawn = 10;
    public const int RecentMatches = 10;

    /// <param name="matches">All matches of the player, the newest first.</param>
    public static StatisticsResponse Calculate(IReadOnlyList<PlayerMatch> matches)
    {
        PlayerMatch[] serious = [.. matches.Where(match => match.IsAgainstPlayers)];
        // Sorting keeps the order of equal ones, so among them the one played last is first.
        FavoritePawn[] pawns =
        [
            .. serious.SelectMany(match => (match.Pawns ?? []).Select(pawn => (Pawn: pawn, match.IsWon)))
                .GroupBy(played => played.Pawn)
                .Select(played => new FavoritePawn(played.Key, played.Count(), Percent(played.Count(p => p.IsWon), played.Count())))
                .OrderByDescending(pawn => pawn.Matches),
        ];
        var commander = serious.Where(match => match.Commander is not null).GroupBy(match => match.Commander!.Value)
            .MaxBy(played => played.Count());

        return new StatisticsResponse(
            [.. Enum.GetValues<GameMode>().Select(mode => OfMode(mode, [.. matches.Where(match => match.Mode == mode)]))],
            new BoardStatistics(serious.Sum(match => match.Captured), serious.Sum(match => match.Lost), serious.Sum(match => match.Home)),
            pawns.FirstOrDefault(),
            pawns.Where(pawn => pawn.Matches >= MatchesForBestPawn).MaxBy(pawn => pawn.WinPercent),
            commander is null ? null : new FavoriteCommander(commander.Key, commander.Count()),
            [
                .. matches.Take(RecentMatches).Select(match => new PlayedMatch(
                    match.Mode, match.Bots, match.Place, (int)(match.EndedAt - match.StartedAt).TotalSeconds, match.EndedAt, match.Points)),
            ]);
    }

    private static ModeStatistics OfMode(GameMode mode, IReadOnlyList<PlayerMatch> matches)
    {
        var (streak, best) = (0, 0);
        foreach (var match in matches.Reverse())
        {
            streak = match.IsWon ? streak + 1 : 0;
            best = Math.Max(best, streak);
        }
        return new ModeStatistics(
            mode, matches.Count, matches.Count(match => match.IsWon), streak, best,
            mode == GameMode.FourPlayers ? [.. Enumerable.Range(1, 4).Select(place => matches.Count(match => match.Place == place))] : []);
    }

    private static int Percent(int part, int all) => (int)Math.Round(100.0 * part / all, MidpointRounding.AwayFromZero);
}
