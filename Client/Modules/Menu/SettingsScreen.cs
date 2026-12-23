using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>Works both as a tab of the main menu and as a screen of its own, with a button to go back.</summary>
internal sealed partial class SettingsScreen : Control, IScreen
{
    private readonly CancellationTokenSource _closed = new();
    private ISettingsStore _settings = null!;
    private ISessionClient _session = null!;
    private IScreenNavigator _navigator = null!;
    private MenuAudio _audio = null!;
    private Slider _music = null!;
    private Slider _effects = null!;
    private Button _polish = null!;
    private Button _english = null!;
    private Button _logout = null!;
    private Label _error = null!;

    public void Initialize(IServiceProvider services)
    {
        _settings = services.GetRequiredService<ISettingsStore>();
        _session = services.GetRequiredService<ISessionClient>();
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _audio = services.GetRequiredService<MenuAudio>();
    }

    public override void _Ready()
    {
        _music = GetNode<Slider>("%Music");
        _effects = GetNode<Slider>("%Effects");
        _polish = GetNode<Button>("%Polish");
        _english = GetNode<Button>("%English");
        _logout = GetNode<Button>("%Logout");
        _error = GetNode<Label>("%Error");

        var standalone = _navigator.Current == ScreenId.Settings;
        var back = GetNode<Button>("%Back");
        back.Visible = GetNode<Control>("%Backdrop").Visible = standalone;
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        GetNode<Label>("%Account").Text = _session.CurrentPlayer?.DisplayName ?? "";

        var current = _settings.Current;
        _music.Value = current.MusicVolume;
        _effects.Value = current.EffectsVolume;
        ShowLanguage(current.Language);

        foreach (var slider in new[] { _music, _effects })
        {
            slider.ValueChanged += _ => SettingsStore.ApplyVolume((float)_music.Value, (float)_effects.Value);
            slider.DragEnded += _ => Save();
        }
        _polish.Pressed += () => ChooseLanguage(Language.Polish);
        _english.Pressed += () => ChooseLanguage(Language.English);
        _logout.Pressed += Logout;
        _audio.Attach(this);
    }

    public override void _ExitTree() => _closed.Cancel();

    private void ChooseLanguage(Language language)
    {
        ShowLanguage(language);
        Save();
    }

    private void ShowLanguage(Language language)
    {
        _polish.SetPressedNoSignal(language == Language.Polish);
        _english.SetPressedNoSignal(language == Language.English);
    }

    private void Save() => _settings.Save(new ClientSettings(
        (float)_music.Value,
        (float)_effects.Value,
        _polish.ButtonPressed ? Language.Polish : Language.English));

    private async void Logout()
    {
        _logout.Disabled = true;
        _error.Visible = false;
        var result = await _session.LogoutAsync(_closed.Token);
        if (_closed.IsCancellationRequested) return;

        if (result.Error is { } error)
        {
            _error.Text = $"error.{error.Code}";
            _error.Visible = true;
            _logout.Disabled = false;
            return;
        }

        _navigator.Show(ScreenId.Login);
    }
}
