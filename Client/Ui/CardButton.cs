using Godot;

namespace Runepawn.Client.Ui;

/// <summary>A button without a look of its own, for a card with what belongs to it. It gets a little smaller while pressed.</summary>
internal partial class CardButton : TouchButton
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
