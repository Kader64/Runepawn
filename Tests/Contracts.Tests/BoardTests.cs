using Runepawn.Contracts.Game;
using Xunit;

namespace Runepawn.Contracts.Tests;

public class BoardTests
{
    [Fact]
    public void Dimensions_describe_one_consistent_board()
    {
        // 10 tiles per quarter: the track turns through the corners of the middle square.
        Assert.Equal(4 * 10, Board.TrackLength);
        // A pawn enters home from the tile before the one in front of its start tile.
        Assert.Equal(Board.TrackLength - 1, Board.TrackTilesPerPawn);
        Assert.Equal([0, Board.TrackLength / 2], Board.DuelStartTiles);
        // Every side of the board looks the same to its player.
        Assert.All(Board.TrackCorners, corner => Assert.Contains((corner + Board.TrackLength / 4) % Board.TrackLength, Board.TrackCorners));
    }

    [Fact]
    public void Every_player_starts_on_their_own_side()
    {
        Assert.Equal(Enumerable.Range(Board.MinPlayers, Board.MaxPlayers - Board.MinPlayers + 1), Board.StartTiles.Keys.Order());
        foreach (var (players, tiles) in Board.StartTiles)
        {
            Assert.Equal(players, tiles.Count);
            Assert.Equal(tiles.Distinct().Order(), tiles);
            Assert.All(tiles, tile => Assert.Equal(0, tile % (Board.TrackLength / 4)));
        }
    }
}
