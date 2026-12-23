using Godot;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Enlarges the picture of the board: a point is shown at <c>point * Scale + Offset</c>. The board always covers its area,
/// so it cannot be lost outside the screen.
/// </summary>
internal sealed class BoardZoom
{
    private const float MaxScale = 2.6f;

    private Rect2 _area;

    public float Scale { get; private set; } = 1;
    public Vector2 Offset { get; private set; }
    public bool IsZoomed => Scale > 1.02f;

    /// <summary>The part of the screen for the board, in viewport pixels.</summary>
    public void SetArea(Rect2 area)
    {
        _area = area;
        Clamp();
    }

    /// <summary>Changes the size and keeps the point under the finger or the mouse in place.</summary>
    public void ZoomAt(Vector2 point, float factor)
    {
        var scale = Mathf.Clamp(Scale * factor, 1, MaxScale);
        Offset = point - (point - Offset) * (scale / Scale);
        Scale = scale;
        Clamp();
    }

    public void Move(Vector2 delta)
    {
        Offset += delta;
        Clamp();
    }

    /// <summary>Two fingers moved from the first pair of points to the second.</summary>
    public void Pinch((Vector2 A, Vector2 B) from, (Vector2 A, Vector2 B) to)
    {
        var (before, after) = ((from.A + from.B) / 2, (to.A + to.B) / 2);
        var distance = from.A.DistanceTo(from.B);
        ZoomAt(before, distance < 1 ? 1 : to.A.DistanceTo(to.B) / distance);
        Move(after - before);
    }

    public void Reset() => (Scale, Offset) = (1, Vector2.Zero);

    private void Clamp()
    {
        // The scaled area must still reach every edge of the area on the screen.
        var most = _area.Position * (1 - Scale);
        var least = _area.End * (1 - Scale);
        Offset = new Vector2(Mathf.Clamp(Offset.X, least.X, most.X), Mathf.Clamp(Offset.Y, least.Y, most.Y));
    }
}
