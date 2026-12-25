using Godot;

namespace Runepawn.Client.Ui;

/// <summary>A straight bar that shows a part of a whole, e.g. points of a level or how often a place was taken. The theme's bar of progress is for bars of 60 and higher.</summary>
internal sealed partial class ValueBar : Control
{
    private const float Edge = 4;
    /// <summary>How much darker the lower end of the fill is.</summary>
    private const float Shadow = 0.12f;

    private readonly float _part;
    private readonly Color _color;

    // Godot needs a constructor without parameters.
    public ValueBar() : this(0, UiColors.Amber) { }

    /// <param name="part">From 0 to 1.</param>
    public ValueBar(float part, Color color)
    {
        (_part, _color) = (Math.Clamp(part, 0, 1), color);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), UiColors.Outline);
        var inside = new Rect2(Vector2.Zero, Size).Grow(-Edge);
        DrawRect(inside, UiColors.Track);
        var fill = new Rect2(inside.Position, new Vector2(inside.Size.X * _part, inside.Size.Y));
        if (fill.Size.X < 1) return;
        var low = _color.Darkened(Shadow);
        DrawPolygon([fill.Position, new(fill.End.X, fill.Position.Y), fill.End, new(fill.Position.X, fill.End.Y)], [_color, _color, low, low]);
    }
}
