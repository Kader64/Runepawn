using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Small helpers for panels that the shared theme does not have.</summary>
internal static class HudStyle
{
    public static StyleBoxFlat Box(Color color, int radius = 24, int margin = 16, Color? border = null, int borderWidth = 0)
    {
        var box = new StyleBoxFlat { BgColor = color, BorderColor = border ?? color };
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(margin);
        box.SetBorderWidthAll(borderWidth);
        return box;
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
