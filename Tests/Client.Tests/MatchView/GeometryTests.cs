using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Game;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class GeometryTests
{
    private static readonly IEnumerable<PawnLocation> Track =
        Enumerable.Range(0, Board.TrackLength).Select(i => new PawnLocation(PawnZone.Track, i));

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 3)]
    [InlineData(1, 4)]
    [InlineData(3, 4)]
    public void Track_is_a_loop_of_touching_tiles(int viewer, int players)
    {
        var layout = new BoardLayout(viewer, players);
        var tiles = Track.Select(location => layout.Position(default, location)).ToList();

        Assert.Equal(Board.TrackLength, tiles.Distinct().Count());
        for (var i = 0; i < tiles.Count; i++)
            Assert.Equal(1, tiles[i].DistanceTo(tiles[(i + 1) % tiles.Count]), 3);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 3)]
    [InlineData(1, 4)]
    [InlineData(3, 4)]
    public void Viewer_starts_at_the_bottom_left(int viewer, int players)
    {
        var layout = new BoardLayout(viewer, players);

        Assert.Equal(new Vector3(-1, 0, 6), layout.Position(default, new(PawnZone.Track, Board.StartTiles[players][viewer])));
        // Clockwise: left, top, right.
        Vector3[] sides = [new(-6, 0, -1), new(1, 0, -6), new(6, 0, 1)];
        var others = Enumerable.Range(0, players).Where(seat => seat != viewer)
            .Select(seat => layout.Position(default, new(PawnZone.Track, Board.StartTiles[players][seat])));
        Assert.All(others, start => Assert.Contains(start, sides));
        Assert.True(layout.Position(new PawnRef(viewer, 0), new(PawnZone.StartBase, 0)) is { X: < 0, Z: > 0 });
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 3)]
    [InlineData(1, 4)]
    [InlineData(3, 4)]
    public void Whole_way_of_a_pawn_has_no_gaps(int seat, int players)
    {
        var start = new PawnLocation(PawnZone.Track, Board.StartTiles[players][seat]);
        var layout = new BoardLayout(0, players);

        var path = layout.Path(seat, start, new(PawnZone.Home, 0));

        Assert.Equal(Board.HomeSteps, path.Count);
        Assert.Equal(Board.TrackTilesPerPawn - 1, path.Count(l => l.Zone == PawnZone.Track));
        Assert.Equal(Board.HomeLaneLength, path.Count(l => l.Zone == PawnZone.HomeLane));
        var tiles = path.SkipLast(1).Prepend(start).Select(l => layout.Position(new PawnRef(seat, 0), l)).ToList();
        for (var i = 1; i < tiles.Count; i++) Assert.Equal(1, tiles[i].DistanceTo(tiles[i - 1]), 3);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 3)]
    [InlineData(1, 4)]
    [InlineData(3, 4)]
    public void Home_places_are_off_the_track(int viewer, int players)
    {
        var layout = new BoardLayout(viewer, players);
        var homes = Enumerable.Range(0, players).SelectMany(seat => Enumerable.Range(0, Board.PawnsPerPlayer)
            .Select(slot => layout.Position(new PawnRef(seat, slot), new(PawnZone.Home, 0)))).ToList();

        Assert.Equal(homes.Count, homes.Distinct().Count());
        Assert.All(homes, home => Assert.All(Track, tile => Assert.True(home.DistanceTo(layout.Position(default, tile)) > 0.7f)));
    }

    [Fact]
    public void Path_goes_over_the_end_of_the_track_and_backwards()
    {
        var last = Board.TrackLength - 1;

        Assert.Equal([new(PawnZone.Track, last), new(PawnZone.Track, 0), new(PawnZone.Track, 1)],
            new BoardLayout(0, 2).Path(1, new(PawnZone.Track, last - 1), new(PawnZone.Track, 1)));
        Assert.Equal([new(PawnZone.Track, 4), new(PawnZone.Track, 3)],
            new BoardLayout(0, 2).Path(0, new(PawnZone.Track, 5), new(PawnZone.Track, 3)));
    }

    [Theory]
    [InlineData(1, 0, 1, 0)]
    [InlineData(2, 0, 0, 1)]
    [InlineData(3, 1, 0, 0)]
    [InlineData(4, -1, 0, 0)]
    [InlineData(5, 0, 0, -1)]
    [InlineData(6, 0, -1, 0)]
    public void Rolled_face_ends_on_top(int value, float x, float y, float z) =>
        Assert.True((DiceFaces.Rotation(value) * new Vector3(x, y, z)).DistanceTo(Vector3.Up) < 0.001f);

    [Theory]
    [InlineData(1920)]
    [InlineData(2400)]
    [InlineData(1440)]
    public void Board_fits_between_the_panels(float height)
    {
        const float width = 1080, top = 150, bottomPanels = 620, fov = 0.34f;
        var camera = CameraFraming.Fit(fov, height / width, top / height, 1 - bottomPanels / height);

        var layout = new BoardLayout(0, 2);
        var tiles = Track.Select(tile => Project(layout.Position(default, tile))).ToList();
        Assert.All(tiles, p => Assert.InRange(p.X, 20, width - 20));
        var (far, near) = (Project(new Vector3(0, 1.5f, -8.2f)).Y, Project(new Vector3(0, 0, 8.2f)).Y);
        Assert.InRange(far, top - 1, near);
        Assert.InRange(near, far, height - bottomPanels + 1);
        // It touches the sides or the panels, so no space is wasted.
        Assert.True(Project(new Vector3(7.6f, 0, 4.5f)).X > width * 0.98f || near - far > (height - bottomPanels - top) * 0.97f);

        Vector2 Project(Vector3 point)
        {
            var local = camera.Basis.Inverse() * (point - camera.Origin);
            var scale = width / 2 / Mathf.Tan(fov / 2) / -local.Z;
            return new Vector2(width / 2 + local.X * scale, height / 2 - local.Y * scale);
        }
    }

    [Fact]
    public void Corners_in_the_contracts_are_where_the_track_turns()
    {
        var layout = new BoardLayout(0, 2);
        Vector3 At(int tile) => layout.Position(default, new(PawnZone.Track, (tile + Board.TrackLength) % Board.TrackLength));

        var turns = Enumerable.Range(0, Board.TrackLength).Where(tile => At(tile) - At(tile - 1) != At(tile + 1) - At(tile));

        Assert.Equal(Board.TrackCorners, turns);
    }
}
