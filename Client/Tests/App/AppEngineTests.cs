using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.App.Diagnostics;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.App;

internal sealed partial class AppEngineTests : EngineTestCase
{
    private const string TestScene = "res://Tests/App/test_screen.tscn";

    private readonly Control _host = new() { Name = "Host" };

    public override void _Ready() => AddChild(_host);

    [EngineTest]
    public async Task Navigator_keeps_one_screen()
    {
        var navigator = Navigator(new() { [ScreenId.Home] = TestScene, [ScreenId.Settings] = TestScene });

        navigator.Show(ScreenId.Home);
        await NextFrameAsync();
        var home = (TestScreen)_host.GetChild(0);
        Check(home.InitializedBeforeTree, "Initialize must run before the screen enters the tree.");

        navigator.Show(ScreenId.Settings);
        await NextFrameAsync();

        Equal(ScreenId.Settings, navigator.Current);
        Equal(1, _host.GetChildCount());
        Check(!IsInstanceValid(home), "The previous screen must be freed.");
    }

    [EngineTest]
    public async Task Screen_may_navigate_from_ready()
    {
        var navigator = Navigator(new() { [ScreenId.Loading] = TestScene, [ScreenId.Match] = TestScene });

        navigator.Show(ScreenId.Loading);
        await NextFrameAsync();
        await NextFrameAsync();

        Equal(ScreenId.Match, navigator.Current);
        Equal(1, _host.GetChildCount());
    }

    [EngineTest]
    public async Task Missing_screen_shows_a_placeholder()
    {
        var navigator = Navigator([]);

        navigator.Show(ScreenId.Loadout);
        await NextFrameAsync();

        Check(_host.GetChild(0) is PlaceholderScreen, "Expected a placeholder.");
    }

    [EngineTest]
    public void Tab_is_mounted_once()
    {
        var navigator = Navigator(new() { [ScreenId.Loadout] = TestScene });
        var container = new Control();
        AddChild(container);

        navigator.MountTab(ScreenId.Loadout, container.GetPath());
        navigator.MountTab(ScreenId.Loadout, container.GetPath());

        Equal(1, container.GetChildCount());
        Check(container.GetChild(0) is TestScreen, "Expected the registered scene.");
    }

    [EngineTest]
    public async Task Back_button_goes_to_the_current_screen_and_not_to_its_tabs()
    {
        var navigator = Navigator(new() { [ScreenId.Home] = TestScene, [ScreenId.Loadout] = TestScene });
        navigator.Show(ScreenId.Home);
        await NextFrameAsync();
        var home = (TestScreen)_host.GetChild(0);
        navigator.MountTab(ScreenId.Loadout, home.GetPath());
        var tab = (TestScreen)home.GetChild(0);
        tab.HandlesBackButton = true;

        Check(!navigator.HandleBackButton(), "App must act when the screen does not handle the press.");
        home.HandlesBackButton = true;
        Check(navigator.HandleBackButton(), "App must not act when the screen handled the press.");

        Equal(2, home.BackButtonPresses);
        Equal(0, tab.BackButtonPresses);
    }

    [EngineTest]
    public async Task Back_button_without_a_handler_is_left_to_the_app()
    {
        var navigator = Navigator([]);
        navigator.Show(ScreenId.Settings);
        await NextFrameAsync();

        Check(!navigator.HandleBackButton(), "A screen without the interface cannot handle the press.");
    }

    [EngineTest]
    public async Task Back_button_is_ignored_while_screens_are_changing()
    {
        var navigator = Navigator(new() { [ScreenId.Home] = TestScene, [ScreenId.Settings] = TestScene });
        navigator.Show(ScreenId.Home);
        await NextFrameAsync();
        var home = (TestScreen)_host.GetChild(0);

        navigator.Show(ScreenId.Settings);

        Check(navigator.HandleBackButton(), "App must not act on a press during a change of screens.");
        Equal(0, home.BackButtonPresses);
        await NextFrameAsync();
    }

    [EngineTest]
    public async Task Screens_change_in_the_dark()
    {
        var fade = new ScreenFade();
        AddChild(fade);
        var navigator = Navigator(new() { [ScreenId.Home] = TestScene, [ScreenId.Settings] = TestScene }, fade);
        // The game starts dark, so the first screen does not wait.
        navigator.Show(ScreenId.Home);
        await NextFrameAsync();
        var home = (TestScreen)_host.GetChild(0);
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        Check(!fade.Visible, "Nothing may cover a screen that is ready.");

        navigator.Show(ScreenId.Settings);
        await NextFrameAsync();
        Check(IsInstanceValid(home) && home.IsInsideTree(), "The old screen must stay until it is dark.");
        Check(navigator.HandleBackButton(), "App must not act on a press during a change of screens.");
        navigator.Show(ScreenId.Loadout);
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);

        Equal(ScreenId.Loadout, navigator.Current);
        Equal(1, _host.GetChildCount());
        Check(_host.GetChild(0) is PlaceholderScreen && !fade.Visible, "The last screen must win.");
    }

    [EngineTest]
    public async Task Window_that_closes_lets_touches_through_at_once()
    {
        var window = new TestWindow();
        AddChild(window);
        window.Open();
        Check(window.IsOpen && window.Visible, "The window must be there from the first frame.");
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        Equal(1f, window.Cover.Modulate.A);

        window.Close();
        Check(!window.IsOpen && window.Visible, "The window must disappear with an animation.");
        Equal(Control.MouseBehaviorRecursiveEnum.Disabled, window.Cover.MouseBehaviorRecursive);
        window.Open();
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        Check(window.IsOpen && window.Visible && window.Cover.Modulate.A == 1, "A window that opens again must stay.");

        window.Close();
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        Check(!window.Visible, "The window must be gone.");
    }

    [EngineTest]
    public void Language_changes_texts_of_code_and_nodes()
    {
        var localizer = new Localizer();
        localizer.Load(["res://App/Translations"]);
        var label = new Label { Text = "app.probe.close" };
        AddChild(label);

        Localizer.Use(Language.Polish);
        Equal("Wróć do gry", localizer.Translate("app.probe.close"));
        Equal("Wróć do gry", label.Tr(label.Text).ToString());

        Localizer.Use(Language.English);
        Equal("Back to the game", localizer.Translate("app.probe.close"));
    }

    [EngineTest]
    public async Task Whole_app_starts_with_the_registered_modules()
    {
        var main = GD.Load<PackedScene>("res://App/Main.tscn").Instantiate();
        AddChild(main);
        await NextFrameAsync();

        Equal(1, main.GetNode("SafeArea/Screen").GetChildCount());
    }

    [EngineTest]
    public async Task Three_finger_tap_opens_one_connection_test()
    {
        var main = GD.Load<PackedScene>("res://App/Main.tscn").Instantiate<Control>();
        AddChild(main);
        await NextFrameAsync();

        for (var finger = 0; finger < 3; finger++) Touch(finger);
        Touch(2);
        await NextFrameAsync();

        Equal(1, main.GetNode("SafeArea").GetChildren().OfType<ConnectionProbeView>().Count());

        void Touch(int finger) => main._Input(new InputEventScreenTouch { Index = finger, Pressed = true });
    }

    [EngineTest]
    public async Task Button_on_the_first_screen_opens_the_connection_test()
    {
        var main = GD.Load<PackedScene>("res://App/Main.tscn").Instantiate<Control>();
        AddChild(main);
        await NextFrameAsync();

        var button = main.GetNode<Button>("SafeArea/ServerButton");
        Check(button.IsVisibleInTree(), "The button must be visible before the login.");
        button.EmitSignal(BaseButton.SignalName.Pressed);

        Equal(1, main.GetNode("SafeArea").GetChildren().OfType<ConnectionProbeView>().Count());
    }

    [EngineTest]
    public void Audio_buses_from_contracts_exist()
    {
        Check(AudioServer.GetBusIndex(AudioBuses.Music) > 0, "No Music bus.");
        Check(AudioServer.GetBusIndex(AudioBuses.Effects) > 0, "No Effects bus.");
        Check(Mathf.Abs(AudioServer.GetBusVolumeLinear(0) - 0.7f) < 0.01f, "The whole game plays at 70% of the full volume.");
    }

    private ScreenNavigator Navigator(Dictionary<ScreenId, string> scenes, ScreenFade? fade = null)
    {
        IServiceProvider? services = null;
        var navigator = new ScreenNavigator(_host, scenes, () => services!, fade);
        services = new ServiceCollection().AddSingleton<IScreenNavigator>(navigator).BuildServiceProvider();
        return navigator;
    }

    private sealed partial class TestWindow : WindowLayer
    {
        public Control Cover => Shade;
        public void Open() => Reveal();
    }
}
