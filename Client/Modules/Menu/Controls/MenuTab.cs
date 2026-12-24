using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Button of the tab bar. The chosen one has a golden symbol and name.</summary>
internal sealed partial class MenuTab : Button
{
    private const string OutlineSize = "outline_size", FontSize = "font_size", FontColor = "font_color";

    private static readonly Color ChosenColor = new("ffe3a6");
    private static readonly Color OtherColor = UiColors.Quiet;

    private TextureRect _symbol = null!;
    private Label _name = null!;

    [Export] public Texture2D? Symbol { get; set; }
    [Export] public Texture2D? ChosenSymbol { get; set; }
    [Export] public string NameKey { get; set; } = "";

    public override void _Ready()
    {
        ToggleMode = true;
        _symbol = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _name = new Label
        {
            Text = NameKey,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_symbol);
        AddChild(_name);
        Resized += Arrange;
        Arrange();
        SetChosen(false);
    }

    public void SetChosen(bool chosen)
    {
        SetPressedNoSignal(chosen);
        _symbol.Texture = chosen ? ChosenSymbol : Symbol;
        _name.ThemeTypeVariation = chosen ? ThemeVariations.SubheadingLabel : ThemeVariations.AccentLabel;
        _name.AddThemeFontSizeOverride(FontSize, TextSize.Text);
        _name.AddThemeColorOverride(FontColor, chosen ? ChosenColor : OtherColor);
        _name.AddThemeConstantOverride(OutlineSize, chosen ? 12 : 0);
    }

    private void Arrange()
    {
        const float symbol = 112;
        _symbol.Position = new Vector2((Size.X - symbol) / 2, 74);
        _symbol.Size = new Vector2(symbol, symbol);
        _name.Position = new Vector2(0, 191);
        _name.Size = new Vector2(Size.X, 60);
    }
}
