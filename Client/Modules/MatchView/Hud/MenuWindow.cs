using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The menu of a match: the volume, and the way out. The match is not paused.</summary>
/// <param name="settings">The volume cannot be changed without it.</param>
internal sealed partial class MenuWindow(ISettingsStore? settings) : MatchWindow
{
    private HSlider _music = null!;
    private HSlider _effects = null!;

    public event Action? LeavePressed;

    public void Open()
    {
        if (settings?.Current is { } current)
        {
            _music.SetValueNoSignal(current.MusicVolume);
            _effects.SetValueNoSignal(current.EffectsVolume);
        }
        Visible = true;
    }

    protected override void Build()
    {
        AddTitle("matchview.menu.title");
        AddOrnament(160);
        _music = AddSlider("matchview.menu.music", 258);
        _effects = AddSlider("matchview.menu.effects", 382);
        AddText(490, 42, Palette.Pale).Text = Tr("matchview.menu.not_paused");
        var bottom = AddButtons(590, "matchview.menu.back", () => Visible = false, "matchview.menu.leave", () => LeavePressed?.Invoke());
        SetHeight(bottom + 64);
        AddCross();
        Dismissed += () => Visible = false;
    }

    private HSlider AddSlider(string key, float top)
    {
        const float left = 56, sliderLeft = 330, row = 124;
        // The whole row can be touched, not only the thin bar.
        top -= (row - 64) / 2;
        var name = HudStyle.Text(52);
        name.AutoTranslateMode = AutoTranslateModeEnum.Always;
        name.Text = key;
        AddAt(name, new Rect2(left, top, sliderLeft - left, row));
        var slider = AddAt(new HSlider { MaxValue = 1, Step = 0.05, FocusMode = FocusModeEnum.None },
            new Rect2(sliderLeft, top, Width - left - sliderLeft, row));
        slider.ValueChanged += _ => Save();
        return slider;
    }

    private void Save()
    {
        if (settings is not null)
            settings.Save(settings.Current with { MusicVolume = (float)_music.Value, EffectsVolume = (float)_effects.Value });
    }
}
