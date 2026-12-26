using Godot;

namespace Runepawn.Client.Ui;

/// <summary>A button that is easy to hit with a finger even where it looks small: the area around it reacts too.</summary>
internal partial class TouchButton : Button
{
    /// <summary>48 dp on a phone 360 dp wide.</summary>
    public const int SmallestTouch = 144;

    public virtual Rect2 TouchArea
    {
        get
        {
            // A short screen draws some parts smaller, but a finger stays the same.
            var scale = GetGlobalTransform().Scale.Clamp(0.5f, 1);
            var missing = (new Vector2(SmallestTouch, SmallestTouch) / scale - Size).Max(Vector2.Zero) / 2;
            return new Rect2(-missing, Size + missing * 2);
        }
    }

    public override bool _HasPoint(Vector2 point) => TouchArea.HasPoint(point);
}
