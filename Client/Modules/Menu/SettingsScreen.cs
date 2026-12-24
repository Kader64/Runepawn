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
    private Slider _music = null!;
    private Slider _effects = null!;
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
    }

    public override void _Ready()
    {
        _music = GetNode<Slider>("%Music");
        _effects = GetNode<Slider>("%Effects");
        _changeLanguage = GetNode<Button>("%ChangeLanguage");
        _languages = GetNode<LanguageWindow>("%Languages");
        _logout = GetNode<Button>("%Logout");
        _error = GetNode<Label>("%Error");
        _note = GetNode<Label>("%Note");

        var standalone = _navigator.Current == ScreenId.Settings;
        var back = GetNode<Button>("%Back");
        back.Visible = GetNode<Control>("%Backdrop").Visible = standalone;
        back.Pressed += () => _navigator.Show(ScreenId.Home);

        var name = _session.CurrentPlayer?.DisplayName ?? "";
        GetNode<Label>("%Account").Text = name;
        GetNode<Label>("%Initial").Text = name.Length > 0 ? name[..1].ToUpperInvariant() : "";

        var current = _settings.Current;
        _music.Value = current.MusicVolume;
        _effects.Value = current.EffectsVolume;
        ShowLanguage(current.Language);

        foreach (var slider in new[] { _music, _effects })
        {
            slider.ValueChanged += _ => SettingsStore.ApplyVolume((float)_music.Value, (float)_effects.Value);
            slider.DragEnded += _ => Save();
        }
        _changeLanguage.Pressed += () => _languages.Open(_language);
        _languages.Chosen += ChooseLanguage;
        _logout.Pressed += () => ScreenTask.Run(LogoutAsync());
        _audio.Attach(this);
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

    /// <summary>A short screen gets smaller spaces, a tall one more air above the title.</summary>
    private void FitHeight()
    {
        const float tight = 1470, loose = 1660, backButton = 140;
        var height = Size.Y - (GetNode<Control>("%Back").Visible ? backButton : 0);
        var air = Mathf.Clamp((height - tight) / (loose - tight), 0, 1);
        int Space(float onShort, float onTall) => Mathf.RoundToInt(Mathf.Lerp(onShort, onTall, air));

        var margin = GetNode<Control>("%Margin");
        margin.AddThemeConstantOverride("margin_top", (int)Mathf.Clamp((height - loose) / 6, 0, 84));
        var column = margin.GetNode<Control>("Column");
        column.AddThemeConstantOverride("separation", Space(8, 28));
        column.GetNode<Control>("Title").AddThemeFontSizeOverride("font_size", Space(92, 112));
        foreach (var (block, below) in new[] { ("Sound", -28), ("Language", 0), ("AccountCard", 0) })
        {
            var pad = column.GetNode<Control>(block + "/Pad");
            pad.AddThemeConstantOverride("margin_top", Space(-10, 6));
            pad.AddThemeConstantOverride("margin_bottom", Space(-6, 10) + below);
            pad.GetNode<Control>("Column").AddThemeConstantOverride("separation", below == 0 ? Space(4, 22) : Space(-28, -4));
        }
    }

    public override void _ExitTree() => _closed.Cancel();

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
        (float)_music.Value,
        (float)_effects.Value,
        _language));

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

        _navigator.Show(ScreenId.Login);
    }
}
