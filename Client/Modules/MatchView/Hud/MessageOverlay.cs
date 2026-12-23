using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>A window over the whole match: a match without a winner, or a problem the player must know about.</summary>
internal sealed partial class MessageOverlay : ColorRect
{
    private readonly Label _title = new()
    {
        ThemeTypeVariation = ThemeVariations.TitleLabel,
        HorizontalAlignment = HorizontalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
    };
    private readonly Label _text = HudStyle.Text(48, HorizontalAlignment.Center);
    private readonly Button _primary = new() { ThemeTypeVariation = ThemeVariations.PrimaryButton, FocusMode = FocusModeEnum.None };
    private readonly Button _secondary = new() { Text = "matchview.result.menu", FocusMode = FocusModeEnum.None };
    private Action? _onPrimary;

    /// <summary>The player goes back to the menu.</summary>
    public event Action? Left;

    public string TitleKey => _title.Text;

    public override void _Ready()
    {
        Color = Palette.Night with { A = 0.8f };
        Visible = false;
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(900, 0) };
        panel.AddThemeStyleboxOverride("panel", HudStyle.Box(new Color("332351"), radius: 44, margin: 60, border: Palette.Gold, borderWidth: 6));
        center.AddChild(panel);
        var column = HudStyle.Spaced(new VBoxContainer(), 40);
        panel.AddChild(column);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        foreach (var control in new Control[] { _title, _text, _primary, _secondary }) column.AddChild(control);
        foreach (var button in new[] { _primary, _secondary }) button.CustomMinimumSize = new Vector2(0, 144);

        _primary.Pressed += () => _onPrimary?.Invoke();
        _secondary.Pressed += () => Left?.Invoke();
    }

    /// <summary>A window with only the way back to the menu.</summary>
    public void Open(string titleKey, string text, Color titleColor) =>
        Open(titleKey, text, titleColor, "matchview.result.menu", () => Left?.Invoke(), withMenuButton: false);

    public void Open(string titleKey, string text, Color titleColor, string primaryKey, Action onPrimary, bool withMenuButton = true)
    {
        (_title.Text, _text.Text, _primary.Text, _onPrimary) = (titleKey, text, primaryKey, onPrimary);
        _title.AddThemeColorOverride("font_color", titleColor);
        _text.Visible = text != "";
        _secondary.Visible = withMenuButton;
        Visible = true;
    }
}
