using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>The list of languages. A touch changes the language at once.</summary>
internal sealed partial class LanguageWindow : MenuWindow
{
    /// <summary>A new language is one line here. Its name is written in the language itself, so it is never translated.</summary>
    private static readonly (Language Language, string Name)[] Languages = [(Language.English, "English"), (Language.Polish, "Polski")];

    private readonly Dictionary<Language, TouchButton> _buttons = [];

    public event Action<Language>? Chosen;

    protected override string TitleKey => "menu.settings.language";

    public static string NameOf(Language language) => Languages.First(l => l.Language == language).Name;

    protected override void Fill(VBoxContainer rows)
    {
        var grid = new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 20);
        grid.AddThemeConstantOverride("v_separation", TouchButton.SmallestTouch - 116);
        var group = new ButtonGroup();
        foreach (var (language, name) in Languages)
        {
            var button = new TouchButton
            {
                Name = language.ToString(),
                Text = name,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = ThemeVariations.FilterButton,
                CustomMinimumSize = new Vector2(0, 116),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = group,
            };
            button.AddThemeFontSizeOverride("font_size", 52);
            button.Pressed += () =>
            {
                Close();
                Chosen?.Invoke(language);
            };
            _buttons[language] = button;
            grid.AddChild(button);
        }
        rows.AddChild(grid);
    }

    public void Open(Language current)
    {
        _buttons[current].SetPressedNoSignal(true);
        Open();
    }
}
