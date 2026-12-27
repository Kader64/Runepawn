using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.Menu;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.Menu;

/// <summary>Runs the real menu screens on App's navigator, with <see cref="FakeServer"/> in place of Network.</summary>
internal sealed partial class MenuHarness : Control
{
    private readonly Control _host = new() { Name = "Host" };

    public MenuHarness(string settingsPath, TimeSpan delay = default)
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        _host.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_host);

        Events = new ClientEventBus(e => GD.PushError(e.ToString()));
        Server = new FakeServer(Events) { Delay = delay };

        ServiceProvider? services = null;
        var collection = new ServiceCollection();
        // The same screens and services as in the app.
        var registry = new ModuleRegistry(collection, new Uri("http://localhost"));
        registry.AddTranslations("res://App/Translations");
        registry.AddTranslations("res://Ui/Translations");
        ClientModules.AddAll(registry);
        Navigator = new ScreenNavigator(_host, MenuScreens(registry), () => services!);
        var localizer = new Localizer();
        localizer.Load(registry.TranslationFolders);

        services = Services = collection
            .AddSingleton<IClientEventBus>(Events)
            .AddSingleton<IScreenNavigator>(Navigator)
            .AddSingleton<ILocalizer>(localizer)
            .AddSingleton<ISessionClient>(Server)
            .AddSingleton<ILoadoutClient>(Server)
            .AddSingleton<IEconomyClient>(Server)
            .AddSingleton<IMatchmakingClient>(Server)
            .AddSingleton<IRoomClient>(Server)
            .AddSingleton<IMatchClient>(Server)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton(new MenuStorage(settingsPath))
            .BuildServiceProvider();
        Localizer.Use(Services.GetRequiredService<ISettingsStore>().Current.Language);
        Events.Subscribe<SettingsChanged>(e => Localizer.Use(e.Settings.Language));
        Events.Subscribe<SessionExpired>(_ => Navigator.Show(ScreenId.Login));
    }

    public ClientEventBus Events { get; }
    public FakeServer Server { get; }
    public ScreenNavigator Navigator { get; }
    public ManualTime Time { get; } = new();
    public ServiceProvider Services { get; }

    public Control Screen => (Control)_host.GetChild(0);

    public T Find<T>(string name) where T : Node => Screen.GetNode<T>("%" + name);

    public override void _Process(double delta) => Events.Pump();

    public override void _ExitTree() => Task.Run(async () => await Services.DisposeAsync()).Wait(TimeSpan.FromSeconds(2));

    private static Dictionary<ScreenId, string> MenuScreens(ModuleRegistry registry) => registry.Screens
        .Where(screen => screen.Key is ScreenId.Loading or ScreenId.Login or ScreenId.Home or ScreenId.Settings)
        .ToDictionary();
}
