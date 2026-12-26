using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.Menu;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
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
    public async Task Name_of_the_player_opens_the_profile_over_the_tabs()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Home);
        await NextFrameAsync();
        var (profile, pager) = (_menu.Find<Control>("ProfileMount"), _menu.Find<Control>("Pager"));
        var player = _menu.Find<Button>("Player");

        player.EmitSignal(BaseButton.SignalName.Pressed);
        await UntilAsync(() => profile.Visible && !pager.Visible && profile.GetChildCount() == 1, "The profile must cover the tabs.");
        Check(_menu.Navigator.HandleBackButton() && pager.Visible, "Back must close the profile.");
        await UntilAsync(() => !profile.Visible, "The profile must slide away.");
        Check(pager.Visible, "The tabs must stay.");

        player.EmitSignal(BaseButton.SignalName.Pressed);
        _menu.Events.Publish(new NameChanged("Raven"));
        _menu.Events.Publish(new TabRequested(ScreenId.Home));
        await UntilAsync(() => !profile.Visible, "The profile must close.");
        Check(pager.Visible && profile.GetChildCount() == 1, "The profile must stay ready.");
        Equal("Raven", _menu.Find<Label>("PlayerName").Text);
    }

    [EngineTest]
    public void Button_of_a_tab_clicks_once()
    {
        // The menu screen has a tab in it, and each of them has its own click.
        var (screen, tab, button) = (new Control(), new Control(), new Button());
        var (screenSound, tabSound) = (new ButtonSound(screen), new ButtonSound(tab));
        AddChild(screen);
        screen.AddChild(screenSound);
        screen.AddChild(tab);
        tab.AddChild(tabSound);
        tab.AddChild(button);

        button.EmitSignal(BaseButton.SignalName.ButtonDown);
        Check(!tabSound.Playing, "A finger that may still scroll must be silent.");
        button.EmitSignal(BaseButton.SignalName.Pressed);

        Check(tabSound.Playing, "The tab must play the click of its button.");
        Check(!screenSound.Playing, "The screen must not play it again.");
    }

    [EngineTest]
    public async Task Every_menu_screen_has_the_common_click()
    {
        foreach (var id in new[] { ScreenId.Login, ScreenId.Home, ScreenId.Settings })
        {
            _menu.Navigator.Show(id);
            await NextFrameAsync();
            Check(_menu.FindChildren("Click", owned: false).OfType<ButtonSound>().Any(), $"{id} must have a click.");
        }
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
        Check(_menu.Find<Button>("Offer").Visible, "A match with a bot must be offered.");

        _menu.Events.Publish(new MatchReady(MatchId.New()));
        await NextFrameAsync();
        Equal(ScreenId.Home, _menu.Navigator.Current);
        await UntilAsync(() => _menu.Navigator.Current == ScreenId.Match, "The match must open after the light of the ring.");
    }

    [EngineTest]
    public async Task Returning_player_skips_the_login_screen()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Loading);
        await ScreenAsync<HomeScreen>();
    }

    [EngineTest]
    public async Task Lost_connection_shows_on_every_tab_and_on_a_screen_opened_later()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Loading);
        await ScreenAsync<HomeScreen>();
        Check(!Bar().Visible, "Nothing is wrong yet.");

        _menu.Events.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
        await NextFrameAsync();
        for (var tab = 0; tab < 4; tab++)
        {
            _menu.Find<TabPager>("Pager").GoTo(tab, animate: false);
            Check(Bar().IsVisibleInTree(), $"No bar on tab {tab}.");
        }

        _menu.Navigator.Show(ScreenId.Login);
        await ScreenAsync<LoginScreen>();
        _menu.Navigator.Show(ScreenId.Home);
        await ScreenAsync<HomeScreen>();
        Check(Bar().Visible, "A new screen must know about the break.");
        _menu.Events.Publish(new ConnectionStateChanged(ConnectionState.Connected));
        await NextFrameAsync();
        Check(!Bar().Visible, "The bar must disappear.");

        ConnectionBar Bar() => _menu.Screen.GetNode<ConnectionBar>("ConnectionBar");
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
        Equal(1, _menu.Find<TabPager>("Pager").Page);
        Equal("", _menu.Find<Label>("Error").Text);
    }

    [EngineTest]
    public async Task Play_is_blocked_until_the_loadout_is_complete()
    {
        var complete = _menu.Server.Loadout;
        _menu.Server.Loadout = complete with { Pawns = [.. complete.Pawns.Take(2)], Commander = null };
        _menu.Server.BlockedForMs = 60_000;
        await ShowHomeAsync();
        await NextFrameAsync();
        var (play, note) = (_menu.Find<ActionButton>("Play"), _menu.Find<Label>("PlayNote"));
        Equal("menu.home.blocked", note.Text);

        _menu.Find<SearchBlock>("Block").Start(1);
        await UntilAsync(() => play.Visible, "Expected the button after the block.");
        Check(play.IsBlocked && note.Visible, "The missing pawns and commander must block the button.");
        Check(note.Text.Contains('2') && !note.Text.StartsWith("menu."), $"Expected what is missing: {note.Text}.");
        Press("Play");
        Equal(0, _menu.Server.Joins);
        Equal(1, _menu.Find<TabPager>("Pager").Page);

        _menu.Events.Publish(new LoadoutSaved(complete with { Commander = null }));
        await NextFrameAsync();
        Check(play.IsBlocked, "The commander is still missing.");
        _menu.Events.Publish(new LoadoutSaved(complete));
        await NextFrameAsync();
        Check(!play.IsBlocked && !note.Visible, "The loadout is complete.");
        Press("Play");
        await NextFrameAsync();
        Equal(1, _menu.Server.Joins);
    }

    [EngineTest]
    public async Task Player_who_left_a_match_sees_a_countdown_instead_of_play()
    {
        _menu.Server.BlockedForMs = 107_000;
        await ShowHomeAsync();
        await NextFrameAsync();
        var block = _menu.Find<SearchBlock>("Block");
        Check(block.Visible && !_menu.Find<Button>("Play").Visible, "Expected the countdown.");
        Equal("1:47", block.Time);

        block.Start(7_200_000);
        Equal("2:00:00", block.Time);

        block.Start(1);
        await UntilAsync(() => _menu.Find<Button>("Play").Visible && !block.Visible, "Expected the button after the block.");
    }

    [EngineTest]
    public async Task Refused_search_starts_the_countdown()
    {
        await ShowHomeAsync();
        (_menu.Server.JoinError, _menu.Server.JoinRetryAfterMs) = (ErrorCode.SearchBlocked, 60_000);
        Press("Play");
        await NextFrameAsync();

        Check(_menu.Find<SearchBlock>("Block").Visible, "Expected the countdown.");
        Check(!_menu.Find<Control>("SearchOverlay").Visible && !_menu.Find<Control>("Notice").Visible, "The countdown is enough.");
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
        Equal(3, pager.Page);
        Equal(0, _menu.Server.Joins);

        await UntilAsync(() => !_menu.Find<Button>("Play").IsVisibleInTree(), "The old page must be hidden.");
        Swipe(new Vector2(200, 1500), new Vector2(600, 10));
        Equal(2, pager.Page);
    }

    /// <summary>The finger as a phone sends it: every event as a mouse and then as a touch.</summary>
    [EngineTest]
    public async Task Finger_turns_the_page_or_scrolls_its_list_but_never_both()
    {
        var size = new Vector2I(1080, 1920);
        var view = new SubViewport { Size = size };
        var pager = new TabPager { Size = size };
        AddChild(view);
        view.AddChild(pager);
        var list = AddList(pager);
        pager.AddChild(new Control());
        pager.GoTo(0, animate: false);
        await NextFrameAsync();
        await NextFrameAsync();

        // Sideways first, then far up without lifting the finger.
        await DragAsync(new(-60, 0), new(-60, 10), new(-60, -150), new(-60, -150), new(-60, -150));
        Equal(0, list.ScrollVertical);
        Equal(1, pager.Page);

        pager.GoTo(0, animate: false);
        await NextFrameAsync();
        await DragAsync(new(0, -60), new(10, -60), new(-150, -60), new(-150, -60), new(-150, -60));
        Check(list.ScrollVertical > 100, $"The list did not follow the finger: {list.ScrollVertical}.");
        Equal(0, pager.Page);
        view.Free();

        async Task DragAsync(params Vector2[] steps)
        {
            var at = new Vector2(800, 1200);
            Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left, Pressed = true, Position = at, GlobalPosition = at });
            Push(new InputEventScreenTouch { Pressed = true, Position = at });
            foreach (var step in steps)
            {
                at += step;
                Push(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = at, GlobalPosition = at, Relative = step });
                Push(new InputEventScreenDrag { Position = at, Relative = step });
                await NextFrameAsync();
            }
            Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at });
            Push(new InputEventScreenTouch { Pressed = false, Position = at });
            await NextFrameAsync();

            void Push(InputEvent input) => view.PushInput(input, inLocalCoords: true);
        }

        static SpringScroll AddList(Control parent)
        {
            var list = new SpringScroll { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            var page = new SpringPage();
            var column = new Control { Name = "Column", CustomMinimumSize = new Vector2(1080, 6000), MouseFilter = Control.MouseFilterEnum.Pass };
            page.AddChild(column);
            column.Owner = page;
            column.UniqueNameInOwner = true;
            list.AddChild(page);
            parent.AddChild(list);
            return list;
        }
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
        foreach (var tab in new[] { 0, 1, 3 })
        {
            pager.GoTo(tab, animate: false);
            Check(((IBackButtonHandler)_menu.Screen).HandleBackButton(), "Back must be handled.");
            Equal(2, pager.Page);
        }
    }

    [EngineTest]
    public async Task Back_button_first_asks_the_open_loadout_page()
    {
        await ShowHomeAsync();
        var page = new PageWithWindow();
        _menu.Find<Control>("LoadoutMount").AddChild(page);
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(1, animate: false);
        var home = (IBackButtonHandler)_menu.Screen;

        Check(home.HandleBackButton() && !page.IsOpen, "The window of the page must be closed first.");
        Equal(1, pager.Page);
        Check(home.HandleBackButton(), "Back must be handled.");
        Equal(2, pager.Page);
    }

    [EngineTest]
    public async Task Battle_tab_shows_the_balances_after_every_visit_to_another_tab()
    {
        await ShowHomeAsync();
        await NextFrameAsync();
        Equal(("1\u00a0250", "40"), (_menu.Find<BalancePlate>("Crowns").Text, _menu.Find<BalancePlate>("Runes").Text));

        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(0, animate: false);
        _menu.Server.Wallet = new(250, 0);
        pager.GoTo(2, animate: false);
        await NextFrameAsync();
        Equal(("250", "0"), (_menu.Find<BalancePlate>("Crowns").Text, _menu.Find<BalancePlate>("Runes").Text));
    }

    [EngineTest]
    public async Task Rewards_of_a_match_fly_to_the_balances_in_the_menu()
    {
        _menu.Services.GetRequiredService<MatchEarnings>();
        _menu.Server.Wallet = new(1250, 40);
        // They arrive during the match, before the menu opens.
        _menu.Events.Publish(Rewarded(new(RewardReason.Match, 80, 0), new(RewardReason.LevelUp, 100, 10)));
        await NextFrameAsync();
        await ShowHomeAsync();
        var earned = _menu.Screen.GetNode<EarnedCurrency>("Earned");
        Check(earned.IsPlaying, "The rewards must be shown.");
        Equal(("1\u00a0070", "30"), Balances());
        var level = _menu.Screen.GetNode<LevelBadge>("Level");
        Check(level.IsPlaying && level.Visible, "The new level must be shown first.");

        await UntilAsync(() => !earned.IsPlaying, "The animation must end.");
        Check(!level.IsPlaying && !level.Visible, "The new level must be gone.");
        Equal(("1\u00a0250", "40"), Balances());

        // Later than the player, who is already looking at another tab.
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(0, animate: false);
        _menu.Server.Wallet = new(1300, 40);
        _menu.Events.Publish(Rewarded(new Reward(RewardReason.Match, 50, 0)));
        await NextFrameAsync();
        Check(!earned.IsPlaying, "It must wait for the Battle tab.");
        pager.GoTo(2, animate: false);
        Check(earned.IsPlaying, "The rewards must be shown after the return.");
        pager.GoTo(0, animate: false);
        Check(!earned.IsPlaying, "It must end with the page.");
        Equal(("1\u00a0300", "40"), Balances());

        // The daily limit of matches against bots is used up.
        pager.GoTo(2, animate: false);
        _menu.Events.Publish(Rewarded());
        await NextFrameAsync();
        Check(!earned.IsPlaying, "Nothing was earned.");

        (string, string) Balances() => (_menu.Find<BalancePlate>("Crowns").Text, _menu.Find<BalancePlate>("Runes").Text);
        MatchRewarded Rewarded(params Reward[] rewards) => new(MatchId.New(), rewards, 0, _menu.Server.Wallet, new PlayerLevel(1, 0, 200));
    }

    [EngineTest]
    public async Task A_tab_can_ask_for_another_one()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(0, animate: false);
        _menu.Events.Publish(new TabRequested(ScreenId.Loadout));
        Equal(1, pager.Page);
    }

    [EngineTest]
    public async Task Battle_tab_fits_on_every_screen()
    {
        await ShowHomeAsync();
        string[] parts = ["Player", "Crowns", "Runes", "Logo", "Ornament", "Showcase", "Mode", "Play"];
        foreach (var size in new Vector2[] { new(1080, 1820), new(1080, 1920), new(1080, 2300), new(1080, 2400), new(1080, 2640), new(1440, 1920), new(3413, 1920) })
        {
            _menu.Size = size;
            await NextFrameAsync();
            var page = _menu.Screen.GetNode<Control>("Pager/Battle/BattlePage");
            var areas = parts.ToDictionary(part => part, part => page.GetNode<Control>(part).GetRect());

            foreach (var (part, area) in areas)
                Check(area.Position.X >= 0 && area.Position.Y >= 0 && area.End.X <= size.X + 1, $"{part} leaves the {size} screen: {area}.");
            Check(areas["Play"].End.Y <= page.Size.Y, $"Play is under the tab bar on {size}: {areas["Play"]} on a page of {page.Size}.");
            Check(areas["Mode"].End.Y <= areas["Play"].Position.Y, $"Mode covers Play on {size}.");
            Check(areas["Player"].End.Y <= areas["Logo"].Position.Y + 1, $"The logo covers the player on {size}.");
            Check(areas["Player"].End.X <= areas["Crowns"].Position.X && areas["Crowns"].End.Y <= areas["Runes"].Position.Y && areas["Runes"].End.Y <= areas["Logo"].Position.Y + 1,
                $"The balances cover something on {size}.");
            Check(Mathf.Abs(areas["Showcase"].Size.Aspect() - 1.2f) < 0.01f, $"The podium lost its ratio on {size}.");
        }
    }

    /// <summary>
    /// Area that a screen gets on different phones: 16:9 with a camera hole and a navigation bar, 16:9, tall, very tall
    /// and unfolded. The view is never narrower than 1080, and App takes the safe area off its height of at least 1920.
    /// </summary>
    private static readonly Vector2[] PhoneAreas = [new(1080, 1720), new(1080, 1920), new(1080, 2340), new(1080, 2640), new(1720, 1920)];

    [EngineTest]
    public async Task Every_screen_fits_and_can_be_touched_on_every_phone()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        var problems = new List<string>();
        foreach (var language in new[] { Language.English, Language.Polish })
        {
            Localizer.Use(language);

            _menu.Server.LoginError = ErrorCode.NoConnection;
            _menu.Navigator.Show(ScreenId.Loading);
            await ScreenAsync<LoadingScreen>();
            await UntilAsync(() => _menu.Find<Button>("Retry").Visible, "Expected a retry button.");
            await CheckPhonesAsync("Loading with an error");
            _menu.Find<Control>("Error").Visible = _menu.Find<Control>("Retry").Visible = false;
            _menu.Find<Control>("Bar").Visible = _menu.Find<Control>("Step").Visible = true;
            await CheckPhonesAsync("Loading");

            _menu.Navigator.Show(ScreenId.Login);
            await ScreenAsync<LoginScreen>();
            Press("Guest");
            await UntilAsync(() => _menu.Find<Label>("Error").Text != "", "Expected an error.");
            await CheckPhonesAsync("Login with an error");
            _menu.Server.LoginError = null;

            _menu.Navigator.Show(ScreenId.Settings);
            await ScreenAsync<SettingsScreen>();
            ShowSettingsError(_menu.Screen);
            await CheckPhonesAsync("Settings");

            await ShowHomeAsync();
            var pager = _menu.Find<TabPager>("Pager");
            await CheckPhonesAsync("Battle tab");
            ShowSettingsError(_menu.Find<Control>("SettingsPage"));
            pager.GoTo(3, animate: false);
            await CheckPhonesAsync("Settings tab");
            var languages = (LanguageWindow)_menu.Find<Control>("SettingsPage").FindChild("Languages", owned: false);
            languages.Open(language);
            await CheckPhonesAsync("Languages");
            languages.Close();
            pager.GoTo(2, animate: false);

            Press("Mode");
            await CheckPhonesAsync("Modes");
            _menu.Find<ModeWindow>("Modes").Close();

            var friends = _menu.Find<FriendsWindow>("Friends");
            friends.Open();
            ((Button)friends.FindChild("JoinRoom", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
            await CheckPhonesAsync("Friends with an error");
            friends.Close();
            await UntilAsync(() => !friends.Visible, "The window must disappear.");

            foreach (var (name, room) in Rooms())
            {
                _menu.Server.SendRoom(room);
                await CheckPhonesAsync(name);
            }
            _menu.Server.SendRoom(null, RoomExit.Removed);
            await CheckPhonesAsync("Removed from a room");

            Press("Play");
            _menu.Time.Advance(TimeSpan.FromSeconds(10));
            await CheckPhonesAsync("Search with an offer");
            _menu.Find<Label>("SearchError").Text = $"error.{ErrorCode.NoConnection}";
            await CheckPhonesAsync("Search");
        }
        Localizer.Use(Language.English);
        Check(problems.Count == 0, string.Join("\n", problems));

        async Task CheckPhonesAsync(string name)
        {
            foreach (var area in PhoneAreas)
            {
                _menu.Size = area;
                await NextFrameAsync();
                await NextFrameAsync();
                foreach (var problem in LayoutProblems(area)) problems.Add($"{name}, {area}: {problem}");
            }
        }
    }

    /// <summary>What the player sees in a room: alone, as its owner with others, and as a guest.</summary>
    private static IEnumerable<(string Name, Room Room)> Rooms()
    {
        var room = FakeServer.OwnRoom();
        var longName = new PlayerSummary(PlayerId.New(), new string('W', ChangeNameRequest.MaxLength));
        yield return ("Own empty room", room);
        yield return ("Own full room", room with { Members = [.. room.Members, new(FakeServer.Friend, RoomMemberState.Playing), new(longName, RoomMemberState.Away)], Bots = 1 });
        yield return ("Room of a friend", room with { Owner = FakeServer.Friend.Player, Members = [new(FakeServer.Friend, RoomMemberState.Ready), new(FakeServer.Player, RoomMemberState.NotReady)] });
    }

    [EngineTest]
    public async Task Owner_fills_a_room_and_starts_the_match()
    {
        await ShowHomeAsync();
        _menu.Find<ModeWindow>("Modes").Open(new ModeChoice(ModeOption.All.Single(o => o.Mode == GameMode.Friends), 1));
        PressIn(_menu.Find<ModeWindow>("Modes"), "ChooseMode");
        Press("Play");
        var friends = _menu.Find<FriendsWindow>("Friends");
        Check(friends.IsOpen, "The window with a new room and a code must open.");
        PressIn(friends, "CreateRoom");
        await NextFrameAsync();
        var page = _menu.Find<RoomPage>("RoomPage");
        Check(!friends.IsOpen && page.IsVisibleInTree(), "The room must take the place of the tab.");
        Equal("K7MWQ4", TextIn(page, "RoomCode"));

        PressIn(page, "RoomMain");
        Check(!_menu.Server.RoomCalls.Contains("start"), "Nobody else is here.");
        PressIn(page, "AddBot");
        await NextFrameAsync();
        PressIn(page, "RemoveBot");
        await NextFrameAsync();

        var own = FakeServer.OwnRoom();
        _menu.Server.SendRoom(own with { Members = [.. own.Members, new(FakeServer.Friend, RoomMemberState.Ready)], CanStart = true });
        await NextFrameAsync();
        PressIn(page, "RoomMain");
        await NextFrameAsync();
        PressIn(page, "Remove");
        await NextFrameAsync();
        PressIn(page, "LeaveRoom");
        await NextFrameAsync();
        Check(!page.Visible && _menu.Find<Control>("BattlePage").Visible, "The Battle tab must be back.");
        Equal("create, bots 1, bots 0, start, remove, leave", string.Join(", ", _menu.Server.RoomCalls));
    }

    [EngineTest]
    public async Task Only_what_changes_in_a_room_moves()
    {
        await ShowHomeAsync();
        var page = _menu.Find<RoomPage>("RoomPage");
        var own = FakeServer.OwnRoom();
        var withFriend = own with { Members = [.. own.Members, new(FakeServer.Friend, RoomMemberState.NotReady)] };
        _menu.Server.SendRoom(own);
        await NextFrameAsync();
        Equal(0, Moving());

        _menu.Server.SendRoom(withFriend);
        await NextFrameAsync();
        Equal(1, Moving());
        _menu.Server.SendRoom(withFriend);
        await NextFrameAsync();
        Equal(0, Moving());

        _menu.Server.SendRoom(withFriend with { Members = [.. own.Members, new(FakeServer.Friend, RoomMemberState.Ready)], CanStart = true });
        await NextFrameAsync();
        Equal(1, Moving());
        await UntilAsync(() => Moving() == 0 && page.Modulate == Colors.White, "The room must come to rest.");

        int Moving() => page.FindChildren("*", owned: false).OfType<RoomRow>().Count(row => row.GetChildren().OfType<Motion>().Any(motion => motion.IsPlaying));
    }

    [EngineTest]
    public async Task Guest_gets_ready_only_with_a_complete_loadout()
    {
        var full = _menu.Server.Loadout;
        _menu.Server.Loadout = full with { Commander = null };
        await ShowHomeAsync();
        await NextFrameAsync();
        await _menu.Server.JoinRoomAsync("ABCDEF");
        await NextFrameAsync();
        var page = _menu.Find<RoomPage>("RoomPage");
        PressIn(page, "RoomMain");
        Equal(1, _menu.Find<TabPager>("Pager").Page);

        _menu.Server.Loadout = full;
        _menu.Events.Publish(new LoadoutSaved(full));
        _menu.Find<TabPager>("Pager").GoTo(2, animate: false);
        await NextFrameAsync();
        PressIn(page, "RoomMain");
        await NextFrameAsync();
        Equal("menu.room.not_ready", ((Button)page.FindChild("RoomMain", owned: false)).Text);
        PressIn(page, "RoomMain");
        await NextFrameAsync();
        Equal("join ABCDEF, ready True, ready False", string.Join(", ", _menu.Server.RoomCalls));
        Check(page.FindChild("Remove", owned: false) is null && page.FindChild("AddBot", owned: false) is null, "Only the owner changes the room.");

        _menu.Server.SendRoom(null, RoomExit.Removed);
        await NextFrameAsync();
        Equal("menu.room.removed", _menu.Find<Label>("Error").Text);
        Check(_menu.Find<Control>("Notice").IsVisibleInTree(), "The player must learn why.");
    }

    [EngineTest]
    public async Task Search_for_four_shows_who_agreed_and_when_bots_come()
    {
        await ShowHomeAsync();
        _menu.Find<ModeWindow>("Modes").Open(new ModeChoice(ModeOption.All.Single(o => o.Mode == GameMode.FourPlayers), 1));
        PressIn(_menu.Find<ModeWindow>("Modes"), "ChooseMode");
        Press("Play");
        await NextFrameAsync();
        _menu.Time.Advance(TimeSpan.FromSeconds(10));
        PlayerSummary[] players = [FakeServer.Friend, FakeServer.Player];
        _menu.Events.Publish(new SearchProgress(players, 4, [], 20_000));
        await NextFrameAsync();
        await NextFrameAsync();
        Equal("Bots join in 0:20", _menu.Find<Label>("SearchNote").Text);
        Press("Offer");
        Equal(1, _menu.Server.StartsNow);
        _menu.Events.Publish(new SearchProgress(players, 4, [FakeServer.Player.Player], 20_000));
        await NextFrameAsync();
        await NextFrameAsync();
        Check(_menu.Find<Button>("Offer").Disabled, "The player has agreed already.");
    }

    private static void PressIn(Node parent, string name) => ((Button)parent.FindChild(name, owned: false)).EmitSignal(BaseButton.SignalName.Pressed);

    private static string TextIn(Node parent, string name) => ((Label)parent.FindChild(name, owned: false)).Text;

    [EngineTest]
    public async Task Backgrounds_cover_the_strips_that_screens_leave_free()
    {
        _menu.Position = new Vector2(0, 130);
        _menu.Size = new Vector2(1080, 1720);
        foreach (var (screen, name) in new[] { (ScreenId.Login, "Backdrop"), (ScreenId.Settings, "Backdrop"), (ScreenId.Home, "Background"), (ScreenId.Home, "SearchOverlay/Shade") })
        {
            _menu.Navigator.Show(screen);
            await NextFrameAsync();
            await NextFrameAsync();
            var place = _menu.Screen.GetNode<Control>(name).GetGlobalRect();
            Check(place.IsEqualApprox(_menu.GetViewportRect()), $"{screen}/{name} covers {place}.");
        }
    }

    private static void ShowSettingsError(Node settings)
    {
        var error = settings.FindChild("Error", owned: false) as Label ?? throw new InvalidOperationException("No error label.");
        error.Text = $"error.{ErrorCode.NoConnection}";
        error.Visible = true;
    }

    private IEnumerable<string> LayoutProblems(Vector2 area)
    {
        // 48 dp, the smallest comfortable size for a finger, on a phone 360 dp wide.
        const float touch = 144;
        var search = _menu.Screen.GetNodeOrNull<Control>("%SearchOverlay");
        // A window lies over the whole viewport, which here is not a phone, so only its size matters.
        var window = _menu.Screen.FindChildren("*", nameof(CanvasLayer), owned: false).OfType<TitledWindow>().FirstOrDefault(window => window.IsOpen);
        var screen = window is null ? new Rect2(_menu.GlobalPosition, area).Grow(1) : _menu.GetViewportRect();
        Node root = window ?? (search is { Visible: true } ? search : (Node)_menu.Screen);
        var parts = root.FindChildren("*", "Control", owned: false).Cast<Control>()
            .Where(part => part.IsVisibleInTree() && part is Label or BaseButton or Slider or ProgressBar)
            .Select(part => (Part: part, Area: part is TouchButton button ? button.GetGlobalTransform() * button.TouchArea : part.GetGlobalRect()))
            // The other tabs are beside the screen.
            .Where(part => part.Area.End.X > screen.Position.X + 1 && part.Area.Position.X < screen.End.X - 1)
            .ToList();
        if (parts.Count == 0) yield return "nothing is visible";
        if (window is not null && (window.Frame.Size.X > area.X || window.Frame.Size.Y > area.Y)) yield return $"the window is too large: {window.Frame.Size}";

        foreach (var (part, place) in parts)
        {
            if (!screen.Encloses(place)) yield return $"{part.Name} leaves the screen: {place}";
            if (part is BaseButton or Slider && (place.Size.X < touch - 0.01f || place.Size.Y < touch - 0.01f))
                yield return $"{part.Name} is too small to touch: {place.Size}";
            if (part is Label { ClipText: false } label && label.GetLineCount() > label.GetVisibleLineCount())
                yield return $"{part.Name} is cut off";
        }

        var touched = parts.Where(part => part.Part is BaseButton or Slider).ToList();
        for (var i = 0; i < touched.Count; i++)
            foreach (var other in touched.Skip(i + 1))
                if (touched[i].Area.Grow(-1).Intersects(other.Area.Grow(-1)))
                    yield return $"{touched[i].Part.Name} covers {other.Part.Name}";
    }

    [EngineTest]
    public async Task Vertical_movement_and_a_tap_do_not_change_the_tab()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");

        Swipe(new Vector2(500, 600), new Vector2(200, 700));
        Equal(2, pager.Page);

        Swipe(_menu.Find<Button>("Play").GetGlobalRect().GetCenter(), new Vector2(6, 0));
        await NextFrameAsync();
        Equal(1, _menu.Server.Joins);
    }

    [EngineTest]
    public async Task Slider_in_settings_does_not_turn_the_page()
    {
        await ShowHomeAsync();
        var pager = _menu.Find<TabPager>("Pager");
        pager.GoTo(3, animate: false);
        await NextFrameAsync();
        var settings = _menu.Screen.FindChild("TabSettings", owned: false);
        var music = (Slider)settings.FindChild("Music", owned: false);

        Swipe(music.GetGlobalRect().GetCenter(), new Vector2(200, 0));

        Equal(3, pager.Page);
        var saved = new MenuStorage(SettingsPath).Settings.MusicVolume;
        Check(saved > 0.6f && Mathf.IsEqualApprox(saved, (float)music.Value), $"The volume was not saved: {saved}.");
        Check(Mathf.IsEqualApprox(saved * SettingsStore.MusicGain, AudioServer.GetBusVolumeLinear(AudioServer.GetBusIndex(AudioBuses.Music))), "The volume was not applied.");
    }

    [EngineTest]
    public async Task Automatic_move_is_off_until_the_player_turns_it_on()
    {
        Check(!new MenuStorage(SettingsPath).Settings.AutoMove, "It must be off at first.");
        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        var row = _menu.Find<SwitchRow>("AutoMove");
        Check(!row.IsOn, "The switch must show that it is off.");

        row.ButtonPressed = true;
        Check(new MenuStorage(SettingsPath).Settings.AutoMove, "The choice was not saved.");

        _menu.Navigator.Show(ScreenId.Home);
        await ScreenAsync<HomeScreen>();
        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        Check(_menu.Find<SwitchRow>("AutoMove").IsOn, "The switch must show the saved choice.");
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

        await ChooseLanguageAsync("Polish");
        Equal(Language.Polish, new MenuStorage(SettingsPath).Settings.Language);
        Equal("pl", TranslationServer.GetLocale());

        await ChooseLanguageAsync("English");
        Equal(Language.English, new MenuStorage(SettingsPath).Settings.Language);
        Equal("en", TranslationServer.GetLocale());

        async Task ChooseLanguageAsync(string name)
        {
            Press("ChangeLanguage");
            await NextFrameAsync();
            var window = _menu.Find<LanguageWindow>("Languages");
            Check(window.IsOpen, "The list of languages must be open.");
            ((Button)window.FindChild(name, owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
            Check(!window.IsOpen, "The choice must close the list.");
        }
    }

    [EngineTest]
    public async Task Mode_window_chooses_what_to_play()
    {
        await ShowHomeAsync();
        var modes = _menu.Find<ModeWindow>("Modes");
        Press("Mode");
        await NextFrameAsync();
        Check(modes.IsOpen, "The window must be open.");

        Swipe(new Vector2(800, 900), new Vector2(-600, 10));
        Equal(2, _menu.Find<TabPager>("Pager").Page);

        Check(((IBackButtonHandler)_menu.Screen).HandleBackButton() && !modes.IsOpen, "Back must close the window first.");
        Press("Mode");
        Check(!Card("Bots2").IsVisibleInTree(), "The number of bots belongs to their mode.");
        Card("bots").EmitSignal(BaseButton.SignalName.Pressed);
        Card("Bots2").EmitSignal(BaseButton.SignalName.Pressed);
        Check(Card("Bots2").IsVisibleInTree() && Card("Bots2").ButtonPressed && !Card("Bots1").ButtonPressed, "Two bots must be chosen.");
        ((Button)modes.FindChild("ChooseMode", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        Check(!modes.IsOpen, "The choice must close the window.");
        Press("Play");
        await NextFrameAsync();
        Equal((GameMode.BotMatch, 2), _menu.Server.Joined);

        // The screen is created again after every match, and the file is read again after a restart.
        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        _menu.Navigator.Show(ScreenId.Home);
        await ScreenAsync<HomeScreen>();
        Press("Play");
        await NextFrameAsync();
        Equal(2, _menu.Server.Joins);
        Equal((GameMode.BotMatch, 2), _menu.Server.Joined);
        var stored = new MenuStorage(SettingsPath).Mode;
        Equal((GameMode.BotMatch, 2), (stored.Option.Mode, stored.Bots));

        Button Card(string name) => (Button)modes.FindChild(name, owned: false);
    }

    [EngineTest]
    public async Task Search_for_four_shows_who_waits()
    {
        await ShowHomeAsync();
        Press("Mode");
        foreach (var button in new[] { "four", "ChooseMode" })
            ((Button)_menu.Find<ModeWindow>("Modes").FindChild(button, owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        Press("Play");
        await NextFrameAsync();
        var players = _menu.Find<SearchPlayers>("SearchPlayers");
        Check(players.Visible, "The player waits first.");
        Equal("R", Letters());

        _menu.Events.Publish(new SearchProgress([new PlayerSummary(PlayerId.New(), "Bartek"), FakeServer.Player], 4));
        await NextFrameAsync();
        Equal("RB", Letters());

        string Letters() => string.Concat(players.GetChildren().OfType<Avatar>().Where(p => !p.IsQueuedForDeletion()).Select(p => p.GetChildren().OfType<Label>().Single().Text));
    }

    [EngineTest]
    public async Task Logout_returns_to_the_login_screen()
    {
        _menu.Server.CurrentPlayer = FakeServer.Player;
        _menu.Navigator.Show(ScreenId.Settings);
        await ScreenAsync<SettingsScreen>();
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        var before = MenuMusic().Single();
        Check(before.GetPlaybackPosition() > 0.5f, "The music must play in the settings.");

        Press("Logout");
        await ScreenAsync<LoginScreen>();
        await NextFrameAsync();

        var after = MenuMusic().Single();
        Check(after.Playing && after.GetPlaybackPosition() < 0.5f, $"The music must start again, it is at {after.GetPlaybackPosition()} s.");
    }

    [EngineTest]
    public async Task Closed_game_takes_its_music_with_it()
    {
        // A new server address starts the game again in the same tree.
        _menu.Navigator.Show(ScreenId.Login);
        await ScreenAsync<LoginScreen>();
        await NextFrameAsync();
        Equal(1, MenuMusic().Count());

        // App closes the services on another thread.
        await Task.Run(async () => await _menu.Services.DisposeAsync());
        await NextFrameAsync();

        Equal(0, MenuMusic().Count());
    }

    private IEnumerable<AudioStreamPlayer> MenuMusic() => GetTree().Root.GetChildren().OfType<AudioStreamPlayer>().Where(player => player.Bus == AudioBuses.Music);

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
        Equal(ModeChoice.Default, new MenuStorage(SettingsPath).Mode);

        using (var file = FileAccess.Open(SettingsPath, FileAccess.ModeFlags.Write)) file.StoreString("[settings]\nmode=\"Chess\"\nbots=9\n");
        Equal(ModeChoice.Default with { Bots = 3 }, new MenuStorage(SettingsPath).Mode);
    }

    [EngineTest]
    public async Task Screen_closed_during_a_request_logs_no_error()
    {
        var log = new ErrorLog();
        OS.AddLogger(log);
        try
        {
            _menu.Server.IsSilent = true;
            await ShowHomeAsync();
            _menu.Navigator.Show(ScreenId.Settings);
            await ScreenAsync<SettingsScreen>();
            Press("Logout");
            _menu.Navigator.Show(ScreenId.Login);
            await ScreenAsync<LoginScreen>();
            await NextFrameAsync();
        }
        finally
        {
            OS.RemoveLogger(log);
        }
        Equal("", string.Join("\n", log.Errors));
    }

    private sealed partial class ErrorLog : Logger
    {
        /// <summary>Errors can come from any thread.</summary>
        public System.Collections.Concurrent.ConcurrentQueue<string> Errors { get; } = new();

        public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify,
            int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces) => Errors.Enqueue($"{code} {rationale}");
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
