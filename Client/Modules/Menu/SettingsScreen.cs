using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>Works both as a tab of the main menu and as a screen of its own, with a button to go back.</summary>
internal sealed partial class SettingsScreen : Control, IScreen, IBackButtonHandler
{
    private readonly CancellationTokenSource _closed = new();
    private ISettingsStore _settings = null!;
    private ISessionClient _session = null!;
    private IScreenNavigator _navigator = null!;
    private MenuAudio _audio = null!;
    private IClientEventBus _events = null!;
    private IDisposable? _names;
    private VolumeSliders _volume = null!;
    private SwitchRow _autoMove = null!;
    private Button _changeLanguage = null!;
    private LanguageWindow _languages = null!;
    private Language _language;
    private Button _logout = null!;
    private Label _error = null!;
    private Label _note = null!;

    public void Initialize(IServiceProvider services)
    {
        _settings = services.GetRequiredService<ISettingsStore>();
        _session = services.GetRequiredService<ISessionClient>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _audio = services.GetRequiredService<MenuAudio>();
        _events = services.GetRequiredService<IClientEventBus>();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _volume = GetNode<VolumeSliders>("%Volume");
        _autoMove = GetNode<SwitchRow>("%AutoMove");
        _changeLanguage = GetNode<Button>("%ChangeLanguage");
        _languages = GetNode<LanguageWindow>("%Languages");
        _logout = GetNode<Button>("%Logout");
        _error = GetNode<Label>("%Error");
        _note = GetNode<Label>("%Note");

        var standalone = _navigator.Current == ScreenId.Settings;
        var back = GetNode<Button>("%Back");
        back.Visible = GetNode<Control>("%Backdrop").Visible = standalone;
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        ShowName(_session.CurrentPlayer?.DisplayName ?? "");
        _names = _events.Subscribe<NameChanged>(e => ShowName(e.Name));

        var current = _settings.Current;
        _volume.Show(current.MusicVolume, current.EffectsVolume);
        _autoMove.Show(current.AutoMove);
        ShowLanguage(current.Language);

        _volume.Changed += () => SettingsStore.ApplyVolume(_volume.Music, _volume.Effects);
        _volume.Released += Save;
        _autoMove.Toggled += _ => Save();
        _changeLanguage.Pressed += () => _languages.Open(_language);
        _languages.Chosen += ChooseLanguage;
        _logout.Pressed += () => ScreenTask.Run(LogoutAsync());
        _audio.PlayMusic(this);
        var margin = GetNode<Control>("%Margin");
        foreach (var side in new[] { "margin_left", "margin_right" }) margin.AddThemeConstantOverride(side, Spacing.ScreenEdge);
        Resized += FitHeight;
        FitHeight();
    }

    public bool HandleBackButton()
    {
        if (!_languages.Visible) return false;
        _languages.Close();
        return true;
    }

    /// <summary>A short screen gets smaller spaces, also below the header.</summary>
    private void FitHeight()
    {
        // The area around the language button that reacts to a finger must not reach the row above it.
        const int aroundButton = (TouchButton.SmallestTouch - 116) / 2;
        const float tight = 1346, loose = 1536, backButton = 140;
        var height = Size.Y - ScreenHeader.Height - (GetNode<Control>("%Back").Visible ? backButton : 0);
        var air = Mathf.Clamp((height - tight) / (loose - tight), 0, 1);
        int Space(float onShort, float onTall) => Mathf.RoundToInt(Mathf.Lerp(onShort, onTall, air));

        var margin = GetNode<Control>("%Margin");
        margin.AddThemeConstantOverride("margin_top", Space(Spacing.Loose, Spacing.Sections));
        var column = margin.GetNode<Control>("Column");
        column.AddThemeConstantOverride("separation", Space(4, 28));
        foreach (var (block, below, separation) in new[]
        {
            ("Sound", -28, Space(-28, -4)), ("Game", 0, Space(aroundButton, Spacing.Parts)), ("AccountCard", 0, Space(4, Spacing.Parts)),
        })
        {
            var pad = column.GetNode<Control>(block + "/Pad");
            pad.AddThemeConstantOverride("margin_top", Space(-14, 6));
            pad.AddThemeConstantOverride("margin_bottom", Space(-10, 10) + below);
            pad.GetNode<Control>("Column").AddThemeConstantOverride("separation", separation);
        }
    }

    public override void _ExitTree()
    {
        _closed.Cancel();
        _names?.Dispose();
    }

    private void ShowName(string name)
    {
        GetNode<Label>("%Account").Text = name;
        GetNode<Avatar>("%Avatar").Show(name);
    }

    private void ChooseLanguage(Language language)
    {
        ShowLanguage(language);
        Save();
    }

    private void ShowLanguage(Language language)
    {
        _language = language;
        _changeLanguage.Text = LanguageWindow.NameOf(language);
    }

    private void Save() => _settings.Save(new ClientSettings(
        _volume.Music,
        _volume.Effects,
        _language,
        _autoMove.IsOn));

    private async Task LogoutAsync()
    {
        _logout.Disabled = true;
        _error.Visible = false;
        _note.Visible = true;
        var result = await _session.LogoutAsync(_closed.Token);
        if (_closed.IsCancellationRequested) return;

        if (result.Error is { } error)
        {
            _error.Text = $"error.{error.Code}";
            _error.Visible = true;
            _note.Visible = false;
            _logout.Disabled = false;
            return;
        }

        _audio.RestartMusic();
        _navigator.Show(ScreenId.Login);
    }
}
