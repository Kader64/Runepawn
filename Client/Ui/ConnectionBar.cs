using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// Says that there is no connection and that the game is restoring it. It has one look and one place on every screen: over the content,
/// right above the panel at the bottom. Touches go through it.
/// </summary>
internal sealed partial class ConnectionBar : PanelContainer
{
    public const int Height = 96;
    /// <summary>The same text stands in the window that a match opens after a longer break.</summary>
    public const string TextKey = "ui.offline";

    public ConnectionBar()
    {
        Name = "ConnectionBar";
        ThemeTypeVariation = ThemeVariations.InfoPanel;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        var text = Look.Line(TextKey, ThemeVariations.SubheadingLabel, default, TextSize.Button, HorizontalAlignment.Center);
        text.VerticalAlignment = VerticalAlignment.Center;
        text.AddThemeColorOverride("font_color", UiColors.Amber);
        AddChild(text);
    }

    /// <param name="panelTop">Where the panel at the bottom starts, measured from the bottom of the parent.</param>
    public void PlaceAbove(float panelTop)
    {
        SetAnchorsPreset(LayoutPreset.CenterBottom);
        const float half = Spacing.ScreenContent / 2f;
        (OffsetLeft, OffsetRight) = (-half, half);
        (OffsetTop, OffsetBottom) = (-panelTop - Spacing.Small - Height, -panelTop - Spacing.Small);
    }
}
