using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// The window for a question, a choice or a message: a title, a line, and below it what the window is for. The titles of all such
/// windows have one size and one distance to the line, only their color may differ.
/// </summary>
internal abstract partial class TitledWindow : SheetWindow
{
    private const int TitleSize = 84;
    private static readonly Vector2 MainButton = new(620, 176);
    /// <summary>The frame of the large button needs more height than this button has, so the whole button is made smaller.</summary>
    private const float MainButtonScale = 0.8f;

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
        Title.AddThemeFontSizeOverride("font_size", TitleSize);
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

    /// <summary>The large orange button, for what the player most likely wants.</summary>
    protected Button AddMainButton(string name, string textKey, Action onPressed)
    {
        var place = new Control { CustomMinimumSize = MainButton, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var button = AddButton(place, name, textKey, 95, onPressed);
        button.ThemeTypeVariation = ThemeVariations.PrimaryLargeButton;
        (button.Size, button.Scale) = (MainButton / MainButtonScale, Vector2.One * MainButtonScale);
        Rows.AddChild(place);
        return button;
    }

    /// <summary>The other choice, below the main button.</summary>
    protected Button AddSecondButton(string name, string textKey, Action onPressed)
    {
        var button = AddButton(Rows, name, textKey, 60, onPressed);
        button.CustomMinimumSize = new Vector2(520, Spacing.WindowButton);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return button;
    }

    private static Button AddButton(Node parent, string name, string textKey, int size, Action onPressed)
    {
        var button = new Button { Name = name, Text = textKey, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", size);
        button.Pressed += onPressed;
        parent.AddChild(button);
        return button;
    }
}
