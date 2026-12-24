using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// The window for a question, a choice or a message: a title, a line, and below it what the window is for. The titles of all such
/// windows have one size and one distance to the line, only their color may differ.
/// </summary>
internal abstract partial class TitledWindow : SheetWindow
{
    /// <summary>Key of the title. A window can also set the text of <see cref="Title"/> itself.</summary>
    protected virtual string TitleKey => "";
    protected Label Title { get; } = new()
    {
        Name = "Title", ThemeTypeVariation = ThemeVariations.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(Inner, 0),
    };

    public override void _Ready()
    {
        base._Ready();
        Rows.AddThemeConstantOverride("separation", Spacing.Parts);
        Title.Text = TitleKey;
        Title.AddThemeFontSizeOverride("font_size", TextSize.Window);
        var heading = new VBoxContainer { Name = "Heading", MouseFilter = Control.MouseFilterEnum.Ignore };
        heading.AddThemeConstantOverride("separation", Spacing.WindowTitle);
        heading.AddChild(Title);
        var line = Look.Picture(Look.Ui(UiNames.Ornament), default);
        line.CustomMinimumSize = new Vector2(0, 30);
        heading.AddChild(line);
        Rows.AddChild(heading);
        Fill();
    }

    public void Open() => Appear();

    /// <summary>Adds to <see cref="SheetWindow.Rows"/> what the window contains below its title.</summary>
    protected abstract void Fill();

    protected Button AddMainButton(string name, string textKey, Action onPressed) => WindowButtons.AddMain(Rows, name, textKey, onPressed);

    protected Button AddSecondButton(string name, string textKey, Action onPressed) => WindowButtons.AddSecond(Rows, name, textKey, onPressed);
}
