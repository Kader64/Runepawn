using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.Menu;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.Menu;

internal sealed partial class MenuEngineTests : EngineTestCase
{
    private const string SettingsPath = "user://menu_test.cfg";

    private MenuHarness _menu = null!;

    public override void _Ready()
    {
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(SettingsPath));
        _menu = new MenuHarness(SettingsPath);
        AddChild(_menu);
        // The test window is not a phone screen, so give the menu one.
        _menu.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _menu.Size = new Vector2(1080, 1920);
    }

    [EngineTest]
    public async Task New_player_goes_from_launch_to_a_found_match()
    {
        _menu.Navigator.Show(ScreenId.Loading);
        await ScreenAsync<LoginScreen>();

        Press("Guest");
        await ScreenAsync<HomeScreen>();
        Equal(FakeServer.Player.DisplayName, _menu.Find<Label>("PlayerName").Text);

        Press("Play");
        await NextFrameAsync();
        Check(_menu.Find<Control>("SearchOverlay").Visible, "The search must be visible.");
        _menu.Time.Advance(TimeSpan.FromSeconds(65));
        await NextFrameAsync();
        Equal("1:05", _menu.Find<Label>("SearchTime").Text);
        Equal(1f, _menu.Find<Label>("SearchSlow").Modulate.A);

        _menu.Events.Publish(new MatchReady(MatchId.New()));
        await NextFrameAsync();
        Equal(ScreenId.Match, _menu.Navigator.Current);
    }

    [EngineTest]
    public async Task Returning_player_skips_the_login_screen()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Loading);
        await ScreenAsync<HomeScreen>();
    }

    [EngineTest]
    public async Task Ongoing_match_is_resumed_after_launch()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Server.ActiveMatch = MatchId.New();
        _menu.Navigator.Show(ScreenId.Loading);
        await UntilAsync(() => _menu.Navigator.Current == ScreenId.Match, "Expected the match screen.");
    }

    [EngineTest]
    public async Task Server_failure_at_launch_can_be_retried()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Server.LoginError = ErrorCode.ServerUnavailable;
        _menu.Navigator.Show(ScreenId.Loading);
        await ScreenAsync<LoadingScreen>();
        await UntilAsync(() => _menu.Find<Button>("Retry").Visible, "Expected a retry button.");
        Equal("error.ServerUnavailable", _menu.Find<Label>("Error").Text);

        _menu.Server.LoginError = null;
        Press("Retry");
        await ScreenAsync<HomeScreen>();
    }

    [EngineTest]
    public async Task Failed_guest_login_can_be_repeated()
    {
        _menu.Server.LoginError = ErrorCode.NoConnection;
        _menu.Navigator.Show(ScreenId.Login);
        await ScreenAsync<LoginScreen>();

        Press("Guest");
        await NextFrameAsync();
        Equal("error.NoConnection", _menu.Find<Label>("Error").Text);
        Check(!_menu.Find<Button>("Guest").Disabled, "The button must work again.");
    }

    [EngineTest]
    public async Task Failed_search_returns_to_the_menu_with_a_reason()
    {
        await ShowHomeAsync();
        Press("Play");
        await NextFrameAsync();
        _menu.Events.Publish(new SearchFailed(new Runepawn.Contracts.Common.Error(ErrorCode.MatchCreationFailed)));

        Check(!_menu.Find<Control>("SearchOverlay").Visible, "The search must be closed.");
        Equal("error.MatchCreationFailed", _menu.Find<Label>("Error").Text);
    }

    [EngineTest]
    public async Task Incomplete_loadout_leads_to_the_loadout_tab()
    {
        await ShowHomeAsync();
        _menu.Server.JoinError = ErrorCode.LoadoutIncomplete;
        Press("Play");
        await NextFrameAsync();
        Check(_menu.Find<Button>("FixLoadout").Visible, "Expected the button to the loadout.");

        Press("FixLoadout");
        Equal(0, _menu.Find<TabPager>("Pager").Page);
        Equal("", _menu.Find<Label>("Error").Text);
    }

    [EngineTest]
    public async Task Search_can_be_cancelled_and_started_again()
    {
        await ShowHomeAsync();
        Press("Play");
        await NextFrameAsync();
        Press("Cancel");
        await NextFrameAsync();
        Check(!_menu.Find<Control>("SearchOverlay").Visible, "The search must be closed.");

        Press("Play");
        await NextFrameAsync();
        Check(_menu.Find<Control>("SearchOverlay").Visible, "The search must open again.");
    }

    [EngineTest]
    public async Task Swipe_changes_the_tab_without_clicking()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");
        var start = _menu.Find<Button>("Play").GetGlobalRect().GetCenter();

        Swipe(start, new Vector2(-600, 10));
        Equal(2, pager.Page);
        Equal(0, _menu.Server.Joins);

        await UntilAsync(() => !_menu.Find<Button>("Play").IsVisibleInTree(), "The old page must be hidden.");
        Swipe(new Vector2(200, 1500), new Vector2(600, 10));
        Equal(1, pager.Page);
    }

    [EngineTest]
    public async Task Back_button_cancels_the_search_then_leaves_the_app()
    {
        await ShowHomeAsync();
        var home = (IBackButtonHandler)_menu.Screen;
        Press("Play");
        await NextFrameAsync();

        Check(home.HandleBackButton(), "Back must cancel the search.");
        await NextFrameAsync();
        Equal(1, _menu.Server.Leaves);
        Check(!_menu.Find<Control>("SearchOverlay").Visible, "The search must be closed.");
        Check(!home.HandleBackButton(), "On the Battle tab App decides.");
    }

    [EngineTest]
    public async Task Back_button_returns_from_the_other_tabs()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");
        foreach (var tab in new[] { 0, 2 })
        {
            pager.GoTo(tab, animate: false);
            Check(((IBackButtonHandler)_menu.Screen).HandleBackButton(), "Back must be handled.");
            Equal(1, pager.Page);
        }
    }

    [EngineTest]
    public async Task Back_button_first_asks_the_open_loadout_page()
    {
        await ShowHomeAsync();
        var page = new PageWithWindow();
        _menu.Find<Control>("LoadoutMount").AddChild(page);
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(0, animate: false);
        var home = (IBackButtonHandler)_menu.Screen;

        Check(home.HandleBackButton() && !page.IsOpen, "The window of the page must be closed first.");
        Equal(0, pager.Page);
        Check(home.HandleBackButton(), "Back must be handled.");
        Equal(1, pager.Page);
    }

    [EngineTest]
    public async Task Battle_tab_fits_on_every_screen()
    {
        await ShowHomeAsync();
        string[] parts = ["Player", "Logo", "Ornament", "Showcase", "Mode", "Play"];
        foreach (var size in new Vector2[] { new(1080, 1820), new(1080, 1920), new(1080, 2300), new(1080, 2400), new(1080, 2640), new(1440, 1920), new(3413, 1920) })
        {
            _menu.Size = size;
            await NextFrameAsync();
            var page = _menu.Screen.GetNode<Control>("Pager/BattlePage");
            var areas = parts.ToDictionary(part => part, part => page.GetNode<Control>(part).GetRect());

            foreach (var (part, area) in areas)
                Check(area.Position.X >= 0 && area.Position.Y >= 0 && area.End.X <= size.X + 1, $"{part} leaves the {size} screen: {area}.");
            // The chosen tab stands 40 above the bar.
            Check(areas["Play"].End.Y <= page.Size.Y - 40, $"Play is under the tab bar on {size}: {areas["Play"]} on a page of {page.Size}.");
            Check(areas["Mode"].End.Y <= areas["Play"].Position.Y, $"Mode covers Play on {size}.");
            Check(areas["Player"].End.Y <= areas["Logo"].Position.Y + 1, $"The logo covers the player on {size}.");
            Equal(250f, page.GetNode<Control>("Play").Size.Y);
            Check(Mathf.Abs(areas["Showcase"].Size.Aspect() - 1.2f) < 0.01f, $"The podium lost its ratio on {size}.");
        }
    }

    [EngineTest]
    public async Task Vertical_movement_and_a_tap_do_not_change_the_tab()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");

        Swipe(new Vector2(500, 600), new Vector2(200, 700));
        Equal(1, pager.Page);

        Swipe(_menu.Find<Button>("Play").GetGlobalRect().GetCenter(), new Vector2(6, 0));
        await NextFrameAsync();
        Equal(1, _menu.Server.Joins);
    }

    [EngineTest]
    public async Task Slider_in_settings_does_not_turn_the_page()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(2, animate: false);
        await NextFrameAsync();
        var settings = _menu.Screen.FindChild("TabSettings", owned: false);
        var music = settings.GetNode<Slider>("%Music");

        Swipe(music.GetGlobalRect().GetCenter(), new Vector2(200, 0));

        Equal(2, pager.Page);
        var saved = new MenuStorage(SettingsPath).Settings.MusicVolume;
        Check(saved > 0.6f && Mathf.IsEqualApprox(saved, (float)music.Value), $"The volume was not saved: {saved}.");
        Check(Mathf.IsEqualApprox(saved, AudioServer.GetBusVolumeLinear(AudioServer.GetBusIndex(AudioBuses.Music))), "The volume was not applied.");
    }

    [EngineTest]
    public async Task Language_is_changed_and_remembered()
    {
        // Also on a Polish phone: run with LANG=pl_PL.UTF-8 to check it.
        Equal(Language.English, new MenuStorage(SettingsPath).Settings.Language);
        Equal("en", TranslationServer.GetLocale());

        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        Check(_menu.Find<Button>("Back").Visible, "Settings opened as a screen need a back button.");

        Press("Polish");
        Equal(Language.Polish, new MenuStorage(SettingsPath).Settings.Language);
        Equal("pl", TranslationServer.GetLocale());

        Press("English");
        Equal(Language.English, new MenuStorage(SettingsPath).Settings.Language);
        Equal("en", TranslationServer.GetLocale());
    }

    [EngineTest]
    public async Task Logout_returns_to_the_login_screen()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        Press("Logout");
        await ScreenAsync<LoginScreen>();
    }

    [EngineTest]
    public async Task Expired_session_during_a_search_closes_the_menu_cleanly()
    {
        await ShowHomeAsync();
        Press("Play");
        await NextFrameAsync();
        _menu.Events.Publish(new SessionExpired());
        await ScreenAsync<LoginScreen>();

        // The freed screen must no longer listen.
        _menu.Events.Publish(new MatchReady(MatchId.New()));
        await NextFrameAsync();
        Equal(ScreenId.Login, _menu.Navigator.Current);
    }

    [EngineTest]
    public void Damaged_settings_file_gives_defaults()
    {
        using (var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write)) file.StoreString("[settings\nmusic=");

        Equal(0.6f, new MenuStorage(SettingsPath).Settings.MusicVolume);
    }

    /// <summary>Stands in for a loadout page with an open window.</summary>
    private sealed partial class PageWithWindow : Control, IBackButtonHandler
    {
        public bool IsOpen { get; private set; } = true;

        public bool HandleBackButton()
        {
            var wasOpen = IsOpen;
            IsOpen = false;
            return wasOpen;
        }
    }

    private async Task ShowHomeAsync()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Home);
        await ScreenAsync<HomeScreen>();
        await NextFrameAsync();
    }

    private void Press(string button) => _menu.Find<Button>(button).EmitSignal(BaseButton.SignalName.Pressed);

    private Task ScreenAsync<T>() where T : Control =>
        UntilAsync(() => _menu.GetNode("Host").GetChildCount() == 1 && _menu.Screen is T, $"Expected {typeof(T).Name}.");

    private async Task UntilAsync(Func<bool> condition, string message)
    {
        var deadline = Time.GetTicksMsec() + 5000;
        while (!condition())
        {
            Check(Time.GetTicksMsec() < deadline, message);
            await NextFrameAsync();
        }
    }

    private void Swipe(Vector2 start, Vector2 move)
    {
        const int steps = 10;
        Button(start, pressed: true);
        for (var i = 1; i <= steps; i++)
            GetViewport().PushInput(new InputEventMouseMotion
            {
                Position = start + move * i / steps,
                GlobalPosition = start + move * i / steps,
                Relative = move / steps,
                ButtonMask = MouseButtonMask.Left,
            }, inLocalCoords: true);
        Button(start + move, pressed: false);

        void Button(Vector2 position, bool pressed) => GetViewport().PushInput(new InputEventMouseButton
        {
            Position = position,
            GlobalPosition = position,
            ButtonIndex = MouseButton.Left,
            ButtonMask = pressed ? MouseButtonMask.Left : 0,
            Pressed = pressed,
        }, inLocalCoords: true);
    }
}
