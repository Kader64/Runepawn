using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Small helpers for panels that the shared theme does not have.</summary>
internal static class HudStyle
{
    /// <summary>The menu and the way back to the whole board, which are easy to hit thanks to <see cref="TouchButton"/>.</summary>
    public static readonly Vector2 MenuButton = new(112, 104);

    /// <summary>Bold letters with a dark edge, readable on any background.</summary>
    public static Label Outlined(Label label, int width)
    {
        // The theme's bold look, but in the label's own size.
        label.ThemeTypeVariation = ThemeVariations.SubheadingLabel;
        label.AddThemeConstantOverride("outline_size", width);
        label.AddThemeConstantOverride("shadow_outline_size", width);
        label.AddThemeColorOverride("font_outline_color", UiColors.Night);
        return label;
    }

    /// <summary>A label for text made in code: names, numbers and texts with arguments.</summary>
    public static Label Text(int size, HorizontalAlignment alignment = HorizontalAlignment.Left) =>
        Sized(new Label
        {
            AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        }, size);

    public static T Sized<T>(T control, int size) where T : Control
    {
        control.AddThemeFontSizeOverride("font_size", size);
        return control;
    }

    public static T Spaced<T>(T container, int separation) where T : BoxContainer
    {
        container.AddThemeConstantOverride("separation", separation);
        container.MouseFilter = Control.MouseFilterEnum.Ignore;
        return container;
    }
}
