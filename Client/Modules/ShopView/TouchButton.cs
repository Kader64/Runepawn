using Godot;

namespace Runepawn.Client.ShopView;

/// <summary>A button that is easy to hit with a finger even where it looks small: the area around it reacts too.</summary>
internal partial class TouchButton : Button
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

/// <summary>A button without a look of its own, for a card together with the plate below it. It gets a little smaller while pressed.</summary>
internal sealed partial class CardButton : TouchButton
{
    private const float PressedScale = 0.97f;

    public CardButton()
    {
        // Pass lets a finger that starts on a card scroll the list.
        MouseFilter = MouseFilterEnum.Pass;
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        ButtonDown += () => Resize(PressedScale);
        ButtonUp += () => Resize(1);
    }

    private void Resize(float scale)
    {
        PivotOffset = Size / 2;
        Scale = Vector2.One * scale;
    }
}
