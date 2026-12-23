using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Button of the tab bar. The chosen one has a larger symbol and an outlined name.</summary>
internal sealed partial class MenuTab : Button
{
    private const string OutlineSize = "outline_size", FontSize = "font_size", FontColor = "font_color";

    private static readonly Color ChosenColor = new("fff3d6");
    private static readonly Color OtherColor = new("cdbfe6");

    private TextureRect _symbol = null!;
    private Label _name = null!;

    [Export] public Texture2D? Symbol { get; set; }
    [Export] public string NameKey { get; set; } = "";
    /// <summary>Pictures with free space around them need more than 1 to look as large as the others.</summary>
    [Export] public float SymbolScale { get; set; } = 1;

    public override void _Ready()
    {
        ToggleMode = true;
        _symbol = new TextureRect
        {
            Texture = Symbol,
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
        SetChosen(false);
    }

    public void SetChosen(bool chosen)
    {
        SetPressedNoSignal(chosen);
        _name.ThemeTypeVariation = chosen ? ThemeVariations.SubheadingLabel : ThemeVariations.AccentLabel;
        _name.AddThemeFontSizeOverride(FontSize, chosen ? 46 : 40);
        _name.AddThemeColorOverride(FontColor, chosen ? ChosenColor : OtherColor);
        _name.AddThemeConstantOverride(OutlineSize, chosen ? 12 : 0);
        Arrange();
    }

    private void Arrange()
    {
        var (size, middle, nameTop) = ButtonPressed ? (150f, 104f, 178f) : (112f, 128f, 190f);
        size *= SymbolScale;
        _symbol.Position = new Vector2((Size.X - size) / 2, middle - size / 2);
        _symbol.Size = new Vector2(size, size);
        _name.Position = new Vector2(0, nameTop);
        _name.Size = new Vector2(Size.X, 60);
    }
}
