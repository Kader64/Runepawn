using Godot;

namespace Runepawn.Client.LoadoutView;

/// <summary>A button that is easy to hit with a finger even where it looks small: the area around it reacts too.</summary>
internal sealed partial class TouchButton : Button
{
    /// <summary>48 dp on a phone 360 dp wide.</summary>
    public const int SmallestTouch = 144;

    public Rect2 TouchArea
    {
        get
        {
            var missing = (new Vector2(SmallestTouch, SmallestTouch) - Size).Max(Vector2.Zero) / 2;
            return new Rect2(-missing, Size + missing * 2);
        }
    }

    public override bool _HasPoint(Vector2 point) => TouchArea.HasPoint(point);
}
