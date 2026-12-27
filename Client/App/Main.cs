using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App.Diagnostics;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>Starts the client: joins the modules, loads texts and shows the first screen.</summary>
internal sealed partial class Main : Control
{
    private const string AppTranslations = "res://App/Translations";
    /// <summary>Texts of the shared components.</summary>
    private const string UiTranslations = "res://Ui/Translations";
    private const string ProbeName = "ConnectionProbe";

    private ServiceProvider _services = null!;
    private ClientEventBus _events = null!;
    private ScreenNavigator _navigator = null!;
    private MarginContainer _safeArea = null!;
    private Uri _serverUrl = null!;
    private Button? _serverButton;

    public override void _Ready()
    {
        _safeArea = GetNode<MarginContainer>("SafeArea");
        GetViewport().SizeChanged += ApplySafeArea;
        ApplySafeArea();

        _serverUrl = ServerAddress.Read();
        var services = new ServiceCollection();
        var registry = new ModuleRegistry(services, _serverUrl);
        registry.AddTranslations(AppTranslations);
        registry.AddTranslations(UiTranslations);
        ClientModules.AddAll(registry);

        _events = new ClientEventBus(e => GD.PushError($"An event handler failed: {e}"));
        var fade = new ScreenFade { Name = "ScreenFade" };
        AddChild(fade);
        _navigator = new ScreenNavigator(GetNode<Control>("SafeArea/Screen"), registry.Screens, () => _services, fade);
        var localizer = new Localizer();
        localizer.Load(registry.TranslationFolders);

        services.AddSingleton<IClientEventBus>(_events);
        services.AddSingleton<IScreenNavigator>(_navigator);
        services.AddSingleton<ILocalizer>(localizer);
        _services = services.BuildServiceProvider();

        Localizer.Use(_services.GetService<ISettingsStore>()?.Current.Language ?? Language.English);
        _events.Subscribe<SettingsChanged>(e => Localizer.Use(e.Settings.Language));
        _events.Subscribe<SessionExpired>(_ => _navigator.Show(ScreenId.Login));

        _navigator.Show(FirstScreen());
        if (OS.IsDebugBuild()) AddServerButton();
        if (OS.IsDebugBuild() && CommandLine.Value("screenshot") is { } path) SaveScreenshot(path);
    }

    /// <summary>
    /// Debug builds open the connection test from any screen with a three-finger tap or F12. Some phones keep that
    /// gesture for screenshots, so the first screens also have a button.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (!OS.IsDebugBuild()) return;
        if (@event is not (InputEventScreenTouch { Pressed: true, Index: 2 }
            or InputEventKey { Pressed: true, Echo: false, Keycode: Key.F12 })) return;
        OpenConnectionTest();
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        _events.Pump();
        if (_serverButton is not null) _serverButton.Visible = _navigator.Current is ScreenId.Loading or ScreenId.Login;
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= ApplySafeArea;
        // Services may only support asynchronous disposal, e.g. a SignalR connection.
        Task.Run(async () => await _services.DisposeAsync()).Wait(TimeSpan.FromSeconds(2));
    }

    public override void _Notification(int what)
    {
        if (what != NotificationWMGoBackRequest || _navigator.HandleBackButton()) return;
        switch (_navigator.Current)
        {
            case ScreenId.Loading or ScreenId.Login or ScreenId.Home:
                GetTree().Quit();
                break;
            case ScreenId.Loadout or ScreenId.Shop or ScreenId.Settings:
                _navigator.Show(ScreenId.Home);
                break;
            // The match handles the back button itself.
        }
    }

    private void AddServerButton()
    {
        _serverButton = new Button
        {
            Name = "ServerButton",
            Text = $"{Tr("app.probe.address")}: {_serverUrl.Authority}",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
        };
        _serverButton.Pressed += OpenConnectionTest;
        _safeArea.AddChild(_serverButton);
    }

    private void OpenConnectionTest()
    {
        if (_safeArea.HasNode(ProbeName)) return;
        var test = new ConnectionProbeView { Name = ProbeName, GameServer = _serverUrl, GameLogin = LogInAsync };
        test.Closed += () =>
        {
            // The services got the address when they were created, so a new one needs a fresh start of the game.
            if (ServerAddress.Read() != _serverUrl) GetTree().ReloadCurrentScene();
        };
        _safeArea.AddChild(test);
    }

    /// <summary>The same login that the game uses, with the account of this device.</summary>
    private async Task<GameLoginResult> LogInAsync()
    {
        if (_services.GetService<ISessionClient>() is not { } session) return new GameLoginResult(false, "No Network module");
        var login = await session.LoginAsGuestAsync();
        return login.IsSuccess
            ? new GameLoginResult(true, login.Value.DisplayName)
            : new GameLoginResult(false, $"{login.Error.Code}: {login.Error.Detail}");
    }

    private static ScreenId FirstScreen() =>
        OS.IsDebugBuild() && Enum.TryParse<ScreenId>(CommandLine.Value("screen"), ignoreCase: true, out var screen)
            ? screen
            : ScreenId.Loading;

    /// <summary>Keeps screens away from the camera cut-out and rounded corners.</summary>
    private void ApplySafeArea()
    {
        if (!OS.HasFeature("mobile")) return;
        var window = DisplayServer.WindowGetSize();
        var safe = DisplayServer.GetDisplaySafeArea();
        if (window.X <= 0 || window.Y <= 0 || safe.Size.X <= 0 || safe.Size.Y <= 0) return;

        var scale = GetViewportRect().Size / window;
        SetMargin("margin_left", safe.Position.X * scale.X);
        SetMargin("margin_top", safe.Position.Y * scale.Y);
        SetMargin("margin_right", (window.X - safe.End.X) * scale.X);
        SetMargin("margin_bottom", (window.Y - safe.End.Y) * scale.Y);

        void SetMargin(string name, float value) =>
            _safeArea.AddThemeConstantOverride(name, Math.Max(0, Mathf.CeilToInt(value)));
    }

    private async void SaveScreenshot(string path)
    {
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng(path);
        GetTree().Quit();
    }
}
