using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The bottom of the screen: the one big button of the moment, or what is happening when there is nothing to press.</summary>
internal sealed partial class TurnPanel : Control
{
    private readonly Button _button = new() { ThemeTypeVariation = ThemeVariations.PrimaryLargeButton, FocusMode = FocusModeEnum.None };
    private readonly PanelContainer _info = new() { ThemeTypeVariation = ThemeVariations.InfoPanel, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Face _buttonFace = new();
    private readonly Face _infoFace = new();

    public Button Button => _button;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Spacing.ScreenContent, 248);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_info);
        AddChild(_button);
        foreach (var control in new Control[] { _button, _info }) control.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _info.AddChild(_infoFace);
        _button.AddChild(_buttonFace);
        _buttonFace.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_buttonFace.OffsetLeft, _buttonFace.OffsetRight, _buttonFace.OffsetBottom) = (50, -50, -24);
    }

    public void ShowAction(Texture2D? picture, string title, string text = "")
    {
        (_button.Visible, _info.Visible) = (true, false);
        _buttonFace.Show(picture, title, text, text == "" ? TextSize.Play : TextSize.Window, isGold: false);
    }

    public void ShowInfo(Texture2D? picture, string title, string text = "")
    {
        (_button.Visible, _info.Visible) = (false, true);
        _infoFace.Show(picture, title, text, TextSize.Heading, isGold: picture is not null);
    }

    /// <summary>A picture, a title and a line of text under it.</summary>
    private sealed partial class Face : HBoxContainer
    {
        private readonly TextureRect _picture = Look.Symbol(null, new Vector2(210, 180));
        private readonly Label _title = new() { ThemeTypeVariation = ThemeVariations.HeadingLabel, AutoTranslateMode = AutoTranslateModeEnum.Disabled };
        private readonly Label _text = HudStyle.Outlined(HudStyle.Text(TextSize.Text), 12);

        public Face()
        {
            Alignment = AlignmentMode.Center;
            HudStyle.Spaced(this, Spacing.Parts);
            AddChild(_picture);
            var texts = HudStyle.Spaced(new VBoxContainer { Alignment = AlignmentMode.Center }, 0);
            texts.AddChild(_title);
            texts.AddChild(_text);
            AddChild(texts);
        }

        public void Show(Texture2D? picture, string title, string text, int titleSize, bool isGold)
        {
            (_picture.Texture, _picture.Visible) = (picture, picture is not null);
            HudStyle.Sized(_title, titleSize);
            _title.Text = title;
            _title.AddThemeColorOverride("font_color", isGold ? UiColors.Amber : UiColors.Cream);
            (_text.Text, _text.Visible) = (text, text != "");
            _title.HorizontalAlignment = _text.HorizontalAlignment = picture is null ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        }
    }
}
