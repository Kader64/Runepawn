using Runepawn.Contracts.Game;
using Xunit;

namespace Runepawn.Contracts.Tests;

public class BoardTests
{
    [Fact]
    public void Dimensions_describe_one_consistent_board()
    {
        // 14 tiles per quarter: the track turns through the corners of the middle square.
        Assert.Equal(4 * 14, Board.TrackLength);
        // A pawn turns into its home lane one tile before its start tile.
        Assert.Equal(Board.TrackLength - 1, Board.TrackTilesPerPawn);
        Assert.Equal([0, Board.TrackLength / 2], Board.DuelStartTiles);
    }
}
