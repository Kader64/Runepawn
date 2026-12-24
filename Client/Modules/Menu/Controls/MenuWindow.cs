using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>A window of the menu: a title with an ornament, and below it what the window is for.</summary>
internal abstract partial class MenuWindow : SheetWindow
{
    protected abstract string TitleKey { get; }

    public override void _Ready()
    {
        base._Ready();
        Rows.AddThemeConstantOverride("separation", 24);
        var title = new Label { Text = TitleKey, ThemeTypeVariation = ThemeVariations.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 84);
        Rows.AddChild(title);
        Rows.AddChild(new TextureRect
        {
            Texture = Look.Ui(UiNames.Ornament),
            CustomMinimumSize = new Vector2(0, 30),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        Fill(Rows);
    }

    /// <summary>Adds what the window contains below its title.</summary>
    protected abstract void Fill(VBoxContainer rows);

    public void Open() => Appear();
}
