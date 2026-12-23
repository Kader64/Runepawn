using Godot;
using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class BoardZoomTests
{
    private readonly BoardZoom _zoom = new();

    public BoardZoomTests() => _zoom.SetArea(new Rect2(0, 200, 1000, 1000));

    [Fact]
    public void Point_under_the_finger_stays_in_place()
    {
        var finger = new Vector2(400, 700);
        _zoom.ZoomAt(finger, 2);
        Assert.Equal(2, _zoom.Scale);
        Assert.Equal(finger, finger * _zoom.Scale + _zoom.Offset);
    }

    [Fact]
    public void Board_never_leaves_its_area()
    {
        _zoom.ZoomAt(new Vector2(500, 700), 2);
        _zoom.Move(new Vector2(9999, 9999));
        Assert.Equal(new Vector2(0, 200), new Vector2(0, 200) * _zoom.Scale + _zoom.Offset);
        _zoom.Move(new Vector2(-9999, -9999));
        Assert.Equal(new Vector2(1000, 1200), new Vector2(1000, 1200) * _zoom.Scale + _zoom.Offset);
    }

    [Fact]
    public void Whole_board_cannot_be_made_smaller_or_moved()
    {
        _zoom.ZoomAt(new Vector2(100, 300), 0.5f);
        _zoom.Move(new Vector2(50, 50));
        Assert.Equal((1f, Vector2.Zero), (_zoom.Scale, _zoom.Offset));
        Assert.False(_zoom.IsZoomed);
    }

    [Fact]
    public void Pinch_scales_with_the_distance_of_the_fingers_and_follows_them()
    {
        _zoom.Pinch((new(400, 700), new(600, 700)), (new(350, 720), new(650, 720)));
        Assert.Equal(1.5f, _zoom.Scale, 0.001f);
        Assert.Equal(new Vector2(500, 720), new Vector2(500, 700) * _zoom.Scale + _zoom.Offset);
    }
}
