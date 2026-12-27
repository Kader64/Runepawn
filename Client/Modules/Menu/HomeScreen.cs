using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>The main menu: four tabs over a shared backdrop, and the search for an opponent on top of them.</summary>
internal sealed partial class HomeScreen : Control, IScreen, IBackButtonHandler
{
    private const int ShopTab = 0;
    private const int LoadoutTab = 1;
    private const int BattleTab = 2;
    private const int SettingsTab = 3;
    /// <summary>The height on the podium below the pawns, so that nothing covers their faces.</summary>
    private const float FrontOfPodium = 0.76f;

    /// <summary>How far the room comes from below.</summary>
    private const float RoomSlide = 160;

    private readonly CancellationTokenSource _closed = new();
    private IScreenNavigator _navigator = null!;
    private ISessionClient _session = null!;
    private ILoadoutClient _loadout = null!;
    private IEconomyClient _economy = null!;
    private IMatchmakingClient _matchmaking = null!;
    private IClientEventBus _events = null!;
    private MatchSearch _search = null!;
    private FriendsRoom _room = null!;
    private MenuAudio _audio = null!;
    private MenuStorage _storage = null!;
    private ILocalizer _texts = null!;
    private ConnectionStatus _connection = null!;
    private readonly ConnectionBar _offline = new();
    private MatchEarnings _earnings = null!;
    private readonly EarnedCurrency _earned = new() { Name = "Earned" };
    private readonly LevelBadge _level = new() { Name = "Level" };
    private readonly Motion _profileMotion = new(), _roomMotion = new();
    private bool _isProfileOpen;
    /// <summary>The first state of the room is there, and what comes now is a change.</summary>
    private bool _isShown;
    private IDisposable? _tabRequests;

    private TabPager _pager = null!;
    private Control _shopMount = null!;
    private Control _loadoutMount = null!;
    private Control _settingsMount = null!;
    /// <summary>The profile, over the tabs and their bar.</summary>
    private Control _profileMount = null!;
    private MenuTab[] _tabs = null!;
    private SearchOverlay _overlay = null!;
    private ChoiceCard _modeCard = null!;
    private ModeWindow _modes = null!;
    private FriendsWindow _friends = null!;
    private Control _battlePage = null!;
    private RoomPage _roomPage = null!;
    private ModeChoice _mode = ModeChoice.Default;
    private PawnPodium _showcase = null!;
    private BalancePlate _crowns = null!;
    private BalancePlate _runes = null!;
    private Control _notice = null!;
    private Label _error = null!;
    private Button _fixLoadout = null!;
    private ActionButton _play = null!;
    private SearchBlock _block = null!;
    /// <summary>The one that plays in the next match. <c>null</c> until the server answers.</summary>
    private PlayerLoadout? _activeLoadout;
    /// <summary>Grows with every saved change, so that an answer asked for before it is not used after it.</summary>
    private int _loadoutChanges;
    private IDisposable? _loadoutSaves;
    private IDisposable? _names;
    private Label _playNote = null!;

    public void Initialize(IServiceProvider services)
    {
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _session = services.GetRequiredService<ISessionClient>();
        _loadout = services.GetRequiredService<ILoadoutClient>();
        _economy = services.GetRequiredService<IEconomyClient>();
        _matchmaking = services.GetRequiredService<IMatchmakingClient>();
        _events = services.GetRequiredService<IClientEventBus>();
        _audio = services.GetRequiredService<MenuAudio>();
        _storage = services.GetRequiredService<MenuStorage>();
        _texts = services.GetRequiredService<ILocalizer>();
        _connection = services.GetRequiredService<ConnectionStatus>();
        _earnings = services.GetRequiredService<MatchEarnings>();
        _room = services.GetRequiredService<FriendsRoom>();
        _search = ActivatorUtilities.CreateInstance<MatchSearch>(services);
    }

    public override void _Notification(int what)
    {
        // Nodes translate plain keys themselves. The text with a number is made in RefreshPlay and ShowRoom.
        if (what != NotificationTranslationChanged || _playNote is null) return;
        RefreshPlay();
        ShowRoom();
    }

    public override void _EnterTree() => AddChild(new ButtonSound(this));

    public override void _Ready()
    {
        _pager = GetNode<TabPager>("%Pager");
        _shopMount = GetNode<Control>("%ShopPage");
        _loadoutMount = GetNode<Control>("%LoadoutMount");
        _settingsMount = GetNode<Control>("%SettingsPage");
        _profileMount = GetNode<Control>("%ProfileMount");
        _overlay = GetNode<SearchOverlay>("%SearchOverlay");
        _showcase = GetNode<PawnPodium>("%Showcase");
        _crowns = GetNode<BalancePlate>("%Crowns");
        _runes = GetNode<BalancePlate>("%Runes");
        _modeCard = GetNode<ChoiceCard>("%Mode");
        _modes = GetNode<ModeWindow>("%Modes");
        _friends = GetNode<FriendsWindow>("%Friends");
        _battlePage = GetNode<Control>("%BattlePage");
        _roomPage = GetNode<RoomPage>("%RoomPage");
        _notice = GetNode<Control>("%Notice");
        _error = GetNode<Label>("%Error");
        _fixLoadout = GetNode<Button>("%FixLoadout");
        _play = GetNode<ActionButton>("%Play");
        _block = GetNode<SearchBlock>("%Block");
        _playNote = GetNode<Label>("%PlayNote");
        _tabs = [GetNode<MenuTab>("%ShopTab"), GetNode<MenuTab>("%LoadoutTab"), GetNode<MenuTab>("%BattleTab"), GetNode<MenuTab>("%SettingsTab")];

        ShowName(_session.CurrentPlayer?.DisplayName ?? "");
        _names = _events.Subscribe<NameChanged>(e => ShowName(e.Name));
        GetNode<Button>("%Player").Pressed += OpenProfile;

        _audio.PlayMusic(this);
        _navigator.MountTab(ScreenId.Shop, _shopMount.GetPath());
        _navigator.MountTab(ScreenId.Loadout, _loadoutMount.GetPath());
        _navigator.MountTab(ScreenId.Settings, _settingsMount.GetPath());

        for (var i = 0; i < _tabs.Length; i++)
        {
            var index = i;
            _tabs[i].Pressed += () => _pager.GoTo(index);
        }
        // Over the page and under the search.
        AddChild(_earned);
        MoveChild(_earned, _overlay.GetIndex());
        AddChild(_level);
        MoveChild(_level, _overlay.GetIndex());
        AddChild(_profileMotion);
        AddChild(_roomMotion);
        _earnings.Arrived += ShowEarnings;
        _pager.PageChanged += OnPageChanged;
        _pager.GoTo(BattleTab, animate: false);

        _play.Activated += () =>
        {
            if (_mode.Option.Mode == GameMode.Friends) _friends.Open();
            else ScreenTask.Run(_search.StartAsync(_mode.Option.Mode, _mode.Bots));
        };
        _friends.Setup(_room.CreateAsync, _room.JoinAsync);
        _roomPage.LeavePressed += () => ScreenTask.Run(_room.LeaveAsync());
        _roomPage.StartPressed += () => ScreenTask.Run(_room.StartAsync());
        _roomPage.ReadyPressed += ready => ScreenTask.Run(_room.SetReadyAsync(ready));
        _roomPage.BotsChosen += bots => ScreenTask.Run(_room.SetBotsAsync(bots));
        _roomPage.RemovePressed += player => ScreenTask.Run(_room.RemoveAsync(player));
        _roomPage.LoadoutNeeded += () => _pager.GoTo(LoadoutTab);
        _room.Changed += OnRoomChanged;
        OnRoomChanged();
        _isShown = true;
        _play.Refused += () => _pager.GoTo(LoadoutTab);
        _loadoutSaves = _events.Subscribe<LoadoutSaved>(e =>
        {
            _loadoutChanges++;
            ShowLoadout(e.Loadout);
        });
        _modeCard.ShowMark(UiNames.IconExpand);
        ShowMode(_storage.Mode);
        _modeCard.Pressed += () => _modes.Open(_mode);
        _modes.Chosen += mode =>
        {
            _storage.Mode = mode;
            ShowMode(mode);
        };
        _block.Ended += RefreshPlay;
        ScreenTask.Run(LoadBlockAsync());
        _overlay.CancelPressed += () => ScreenTask.Run(_search.CancelAsync());
        _overlay.OfferPressed += () => ScreenTask.Run(_search.OffersBot ? _search.PlayWithBotAsync() : _search.StartNowAsync());
        _fixLoadout.Pressed += () => _pager.GoTo(LoadoutTab);
        _search.Changed += OnSearchChanged;
        _tabRequests = _events.Subscribe<TabRequested>(e => OpenTab(e.Tab));
        // Above the tab bar, so that it is there on every tab. The search covers it, because it stops when the connection breaks.
        AddChild(_offline);
        MoveChild(_offline, _overlay.GetIndex());
        PlaceOffline();
        _connection.Changed += ShowConnection;
        ShowConnection();
    }

    public bool HandleBackButton()
    {
        if (_search.State != SearchState.Idle)
        {
            // Does nothing when the search is already being cancelled or a match was found.
            ScreenTask.Run(_search.CancelAsync());
            return true;
        }

        if (_modes.IsOpen)
        {
            _modes.Close();
            return true;
        }

        if (_friends.IsOpen)
        {
            _friends.Close();
            return true;
        }

        if (_isProfileOpen)
        {
            if (!HandledBy(_profileMount)) CloseProfile();
            return true;
        }

        // The page may have something open that has to be closed first.
        var mount = _pager.Page switch { ShopTab => _shopMount, LoadoutTab => _loadoutMount, SettingsTab => _settingsMount, _ => null };
        if (mount is not null && HandledBy(mount)) return true;

        if (_pager.Page == BattleTab) return false;
        _pager.GoTo(BattleTab);
        return true;

        static bool HandledBy(Node mount) => mount.GetChildren().OfType<IBackButtonHandler>().Any(page => page.HandleBackButton());
    }

    public override void _Process(double delta)
    {
        if (_overlay.Visible) _overlay.ShowTime(_search);
    }

    public override void _ExitTree()
    {
        _closed.Cancel();
        _connection.Changed -= ShowConnection;
        _room.Changed -= OnRoomChanged;
        _earnings.Arrived -= ShowEarnings;
        _tabRequests?.Dispose();
        _loadoutSaves?.Dispose();
        _names?.Dispose();
        _search.Dispose();
    }

    private void ShowConnection() => _offline.Visible = _connection.IsReconnecting;

    private void ShowName(string name)
    {
        GetNode<Label>("%PlayerName").Text = name;
        GetNode<Avatar>("%Avatar").Show(name);
    }

    private void OpenProfile()
    {
        // The first time only now, because most visits to the menu do not need it.
        _navigator.MountTab(ScreenId.Profile, _profileMount.GetPath());
        FinishEarnings();
        ShowProfile(true);
    }

    private void CloseProfile()
    {
        ShowProfile(false);
        ShowEarnings();
    }

    /// <summary>The profile slides in from the bottom and back. Once it is there, the tabs under it are hidden, so they take no touches and draw nothing.</summary>
    private void ShowProfile(bool isOpen)
    {
        // The end of the last movement must not hide what appears now.
        _profileMotion.Finish();
        _isProfileOpen = isOpen;
        _pager.SwipeEnabled = !isOpen;
        _profileMount.MouseBehaviorRecursive = isOpen ? MouseBehaviorRecursiveEnum.Inherited : MouseBehaviorRecursiveEnum.Disabled;
        _profileMount.Visible = true;
        ShowTabs(true);
        PlaceOffline();
        _profileMotion.Play(Motion.PageSeconds, t =>
        {
            var hidden = isOpen ? 1 - Motion.Slow(t) : t * t;
            Motion.Shift(_profileMount, Vector2.Down * hidden * GetViewportRect().Size.Y);
        }, () =>
        {
            _profileMount.Visible = isOpen;
            ShowTabs(!isOpen);
        });

        void ShowTabs(bool areShown) => _pager.Visible = GetNode<Control>("TabBar").Visible = areShown;
    }

    private void PlaceOffline() => _offline.PlaceAbove(_isProfileOpen ? 0 : -GetNode<Control>("TabBar").OffsetTop);

    private void OnPageChanged(int page)
    {
        for (var i = 0; i < _tabs.Length; i++) _tabs[i].SetChosen(i == page);
        // The balances leave the screen with the page.
        FinishEarnings();
        if (page != BattleTab)
        {
            _search.ClearError();
            _room.ClearNotice();
        }
        // The player may have just changed the loadout or bought something in the other tabs.
        else
        {
            ScreenTask.Run(RefreshShowcaseAsync());
            ScreenTask.Run(RefreshBalancesAsync());
            ShowEarnings();
        }
    }

    private void FinishEarnings()
    {
        _level.Finish();
        _earned.Finish();
    }

    /// <summary>The new level, and then what the last match gave flies to the balances. On another tab it waits for the return to this one.</summary>
    private void ShowEarnings()
    {
        // In a room the balances are not on the screen.
        if (_pager.Page != BattleTab || _isProfileOpen || _room.Room is not null || _earnings.Take() is not { } match) return;
        var levels = match.Rewards.Where(reward => reward.Reason == RewardReason.LevelUp).ToList();
        if (levels.Count > 0)
            _level.Play(_showcase, match.Level.Level, new Wallet(levels.Sum(reward => reward.Crowns), levels.Sum(reward => reward.Runes)), _texts);
        _earned.Play(_showcase, FrontOfPodium, levels.Count > 0 ? LevelBadge.Seconds : 0,
            (_crowns, match.Rewards.Sum(reward => reward.Crowns), match.Wallet.Crowns),
            (_runes, match.Rewards.Sum(reward => reward.Runes), match.Wallet.Runes));
    }

    private void OpenTab(ScreenId tab)
    {
        // The search has to stay on the Battle tab.
        if (_search.State != SearchState.Idle) return;
        if (_isProfileOpen) CloseProfile();
        switch (tab)
        {
            case ScreenId.Shop: _pager.GoTo(ShopTab); break;
            case ScreenId.Loadout: _pager.GoTo(LoadoutTab); break;
            case ScreenId.Settings: _pager.GoTo(SettingsTab); break;
        }
    }

    /// <summary>Without an answer the last known balances stay.</summary>
    private async Task RefreshBalancesAsync()
    {
        var result = await _economy.GetWalletAsync(_closed.Token);
        // What is flying to the balances already ends with the newest ones.
        if (_closed.IsCancellationRequested || !result.IsSuccess || _earned.IsPlaying) return;
        _crowns.Show(result.Value.Wallet.Crowns);
        _runes.Show(result.Value.Wallet.Runes);
    }

    private async Task RefreshShowcaseAsync()
    {
        var changes = _loadoutChanges;
        var result = await _loadout.GetLoadoutAsync(_closed.Token);
        if (!_closed.IsCancellationRequested && result.IsSuccess && changes == _loadoutChanges) ShowLoadout(result.Value.Loadout);
    }

    private void ShowLoadout(PlayerLoadout loadout)
    {
        _activeLoadout = loadout;
        _showcase.ShowPawns(loadout.Pawns);
        RefreshPlay();
        ShowRoom();
    }

    /// <summary>What the loadout lacks to start a match, as a translated text, or <c>null</c>. The server checks it again.</summary>
    private string? MissingInLoadout()
    {
        if (_activeLoadout is not { } loadout) return null;
        var pawns = PlayerLoadout.PawnCount - loadout.Pawns.Count;
        if (pawns <= 0) return loadout.Commander is null ? _texts.Translate("menu.home.missing_commander") : null;
        var key = loadout.Commander is null ? "menu.home.missing_pawns_and_commander" : "menu.home.missing_pawns";
        return _texts.Translate(Plurals.Key(key, pawns), pawns);
    }

    private void ShowMode(ModeChoice mode)
    {
        _mode = mode;
        _modeCard.Show(mode.Option.Icon, mode.Option.NameKey, mode.InfoKey ?? mode.Option.InfoKey);
        RefreshPlay();
    }

    /// <summary>The player may have left the last match. Without an answer the server still refuses the search with the time left.</summary>
    private async Task LoadBlockAsync()
    {
        var result = await _matchmaking.GetLeavePenaltyAsync(_closed.Token);
        if (!_closed.IsCancellationRequested && result.IsSuccess) StartBlock(result.Value.BlockedForMs);
    }

    private void StartBlock(int leftMs)
    {
        _block.Start(leftMs);
        RefreshPlay();
    }

    /// <summary>Matches against bots and with friends are open also during the block after leaving a match, but every match needs a complete loadout.</summary>
    private void RefreshPlay()
    {
        var blocked = _block.IsActive && _mode.Option.Mode is not (GameMode.BotMatch or GameMode.Friends);
        var missing = MissingInLoadout();
        _block.Visible = blocked;
        _play.Visible = !blocked;
        _play.IsBlocked = missing is not null;
        _playNote.Visible = blocked || missing is not null;
        _playNote.Text = blocked ? "menu.home.blocked" : missing ?? "";
        _playNote.ThemeTypeVariation = blocked ? ThemeVariations.NoteLabel : ThemeVariations.ErrorLabel;
    }

    /// <summary>A room takes the place of the Battle tab, so the other tabs stay within reach.</summary>
    private void OnRoomChanged()
    {
        var wasInRoom = _roomPage.Visible;
        _roomPage.Visible = _room.Room is not null;
        _battlePage.Visible = !_roomPage.Visible;
        ShowRoom();
        ShowNotice();
        if (_roomPage.Visible == wasInRoom) return;
        SlideIn(_roomPage.Visible ? _roomPage : _battlePage);
        if (_roomPage.Visible)
        {
            _friends.Close();
            FinishEarnings();
        }
        else
        {
            _roomPage.Forget();
            ScreenTask.Run(RefreshBalancesAsync());
            ShowEarnings();
        }
    }

    /// <summary>One page of the tab takes the place of the other. After a match the whole screen appears at once, together with the room.</summary>
    private void SlideIn(Control page)
    {
        _roomMotion.Finish();
        if (!_isShown) return;
        _roomMotion.Play(Motion.PageSeconds, t =>
        {
            Motion.Fade(page, t);
            Motion.Shift(page, Vector2.Down * RoomSlide * (1 - Motion.Slow(t)));
        });
    }

    private void ShowRoom()
    {
        if (_room.Room is { } room) _roomPage.Show(room, _session.CurrentPlayer?.Player, MissingInLoadout(), _room.Error);
    }

    /// <summary>Why the last search or the room ended.</summary>
    private void ShowNotice()
    {
        var text = _search.Error is { } error ? $"error.{error.Code}" : _room.Notice;
        _notice.Visible = _search.State == SearchState.Idle && text is not null;
        _error.Text = text ?? "";
        _fixLoadout.Visible = _search.Error?.Code is ErrorCode.LoadoutIncomplete
            or ErrorCode.LoadoutDuplicatePawn or ErrorCode.PawnNotOwned or ErrorCode.CommanderNotOwned;
    }

    private void OnSearchChanged()
    {
        var active = _search.State != SearchState.Idle;
        _overlay.Visible = active;
        _pager.SwipeEnabled = !active;
        _overlay.ShowState(_search, _session.CurrentPlayer);

        // During a search the overlay shows the error.
        if (_search.Error is { Code: ErrorCode.SearchBlocked, RetryAfterMs: { } left })
        {
            StartBlock(left);
            // The countdown says it all.
            _search.ClearError();
            return;
        }
        ShowNotice();

        if (_search.State != SearchState.Found) return;
        _audio.StopMusic();
        _overlay.ShowFound(() => _navigator.Show(ScreenId.Match));
    }
}
