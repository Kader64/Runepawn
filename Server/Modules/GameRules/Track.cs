using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules;

/// <summary>Converts the steps travelled by a pawn into its place on the board.</summary>
internal static class Track
{
    public static readonly PawnLocation StartBase = new(PawnZone.StartBase, 0);

    /// <param name="players">Number of seats in the match, which decides where each of them starts.</param>
    public static PawnLocation Locate(int players, int seat, int steps) => steps switch
    {
        < 0 or > Board.HomeSteps => throw new ArgumentOutOfRangeException(nameof(steps), steps, null),
        Board.HomeSteps => new PawnLocation(PawnZone.Home, 0),
        >= Board.TrackTilesPerPawn => new PawnLocation(PawnZone.HomeLane, steps - Board.TrackTilesPerPawn),
        _ => new PawnLocation(PawnZone.Track, Wrap(Board.StartTiles[players][seat] + steps)),
    };

    /// <summary>The tile <paramref name="offset"/> tiles further clockwise, or behind when it is negative.</summary>
    public static int Offset(int trackIndex, int offset) => Wrap(trackIndex + offset);

    /// <summary>The shorter way between two tiles: positive when <paramref name="to"/> is ahead, negative when it is behind.</summary>
    public static int Distance(int from, int to)
    {
        var ahead = Wrap(to - from);
        return ahead <= Board.TrackLength / 2 ? ahead : ahead - Board.TrackLength;
    }

    private static int Wrap(int index) => (index % Board.TrackLength + Board.TrackLength) % Board.TrackLength;
}
