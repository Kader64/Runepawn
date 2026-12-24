using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>The two buttons at the bottom of a window, below each other in its middle.</summary>
internal static class WindowButtons
{
    private static readonly Vector2 MainSize = new(620, 176), SecondSize = new(520, Spacing.WindowButton);
    /// <summary>The frame of the large button needs more height than this button has, so the whole button is made smaller.</summary>
    private const float MainScale = 0.8f;

    /// <summary>The large orange button, for what the player most likely wants.</summary>
    public static Button AddMain(Container rows, string name, string textKey, Action onPressed)
    {
        var place = new Control { CustomMinimumSize = MainSize, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var button = Add(place, name, textKey, TextSize.LargeButton, onPressed);
        button.ThemeTypeVariation = ThemeVariations.PrimaryLargeButton;
        (button.Size, button.Scale) = (MainSize / MainScale, Vector2.One * MainScale);
        rows.AddChild(place);
        return button;
    }

    /// <summary>The other choice, below the main button.</summary>
    public static Button AddSecond(Container rows, string name, string textKey, Action onPressed)
    {
        var button = Add(rows, name, textKey, TextSize.Strong, onPressed);
        button.CustomMinimumSize = SecondSize;
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return button;
    }

    private static Button Add(Node parent, string name, string textKey, int size, Action onPressed)
    {
        var button = new Button { Name = name, Text = textKey, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", size);
        button.Pressed += onPressed;
        parent.AddChild(button);
        return button;
    }
}
