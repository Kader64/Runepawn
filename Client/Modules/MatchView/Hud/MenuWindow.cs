using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The menu of a match: the volume, and the way out. The match is not paused.</summary>
/// <param name="settings">The volume cannot be changed without it.</param>
internal sealed partial class MenuWindow(ISettingsStore? settings) : TitledWindow
{
    private const int NameWidth = 264;

    private HSlider _music = null!;
    private HSlider _effects = null!;

    public event Action? LeavePressed;

    protected override string TitleKey => "matchview.menu.title";
    protected override bool TakesSwipes => false;

    public new void Open()
    {
        if (settings?.Current is { } current)
        {
            _music.SetValueNoSignal(current.MusicVolume);
            _effects.SetValueNoSignal(current.EffectsVolume);
        }
        base.Open();
    }

    protected override void Fill()
    {
        // The rows are high enough for a finger, so they need no space between them.
        var sliders = HudStyle.Spaced(new VBoxContainer(), 0);
        Rows.AddChild(sliders);
        _music = AddSlider(sliders, "matchview.menu.music");
        _effects = AddSlider(sliders, "matchview.menu.effects");
        AddText("matchview.menu.not_paused", ThemeVariations.NoteLabel, 44, UiColors.Pale);
        AddMainButton("Back", "matchview.menu.back", Close);
        AddSecondButton("Leave", "matchview.menu.leave", () => LeavePressed?.Invoke());
    }

    private HSlider AddSlider(Container sliders, string key)
    {
        var row = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        sliders.AddChild(row);
        var name = HudStyle.Text(52);
        name.AutoTranslateMode = AutoTranslateModeEnum.Always;
        name.Text = key;
        name.CustomMinimumSize = new Vector2(NameWidth, 0);
        row.AddChild(name);
        // The whole row can be touched, not only the thin bar.
        var slider = new HSlider
        {
            MaxValue = 1, Step = 0.05, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 124),
        };
        row.AddChild(slider);
        slider.ValueChanged += _ => Save();
        return slider;
    }

    private void Save()
    {
        if (settings is not null)
            settings.Save(settings.Current with { MusicVolume = (float)_music.Value, EffectsVolume = (float)_effects.Value });
    }
}
