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
    private readonly VolumeSliders _volume = new();

    public event Action? LeavePressed;

    protected override string TitleKey => "matchview.menu.title";
    protected override bool TakesSwipes => false;

    public new void Open()
    {
        if (settings?.Current is { } current) _volume.Show(current.MusicVolume, current.EffectsVolume);
        base.Open();
    }

    protected override void Fill()
    {
        Rows.AddChild(_volume);
        _volume.Changed += Save;
        AddText("matchview.menu.not_paused", ThemeVariations.NoteLabel, TextSize.Text, UiColors.Pale);
        AddMainButton("Back", "matchview.menu.back", Close);
        AddSecondButton("Leave", "matchview.menu.leave", () => LeavePressed?.Invoke());
    }

    private void Save()
    {
        if (settings is not null)
            settings.Save(settings.Current with { MusicVolume = _volume.Music, EffectsVolume = _volume.Effects });
    }
}
