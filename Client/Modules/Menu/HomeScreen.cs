using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>The main menu: three tabs over a shared backdrop, and the search for an opponent on top of them.</summary>
internal sealed partial class HomeScreen : Control, IScreen, IBackButtonHandler
{
    private const int LoadoutTab = 0;
    private const int BattleTab = 1;
    private const int SettingsTab = 2;

    private readonly CancellationTokenSource _closed = new();
    private IScreenNavigator _navigator = null!;
    private ISessionClient _session = null!;
    private ILoadoutClient _loadout = null!;
    private IClientEventBus _events = null!;
    private MatchSearch _search = null!;
    private MenuAudio _audio = null!;
    private IDisposable? _connection;

    private TabPager _pager = null!;
    private Control _loadoutMount = null!;
    private Control _settingsMount = null!;
    private MenuTab[] _tabs = null!;
    private SearchOverlay _overlay = null!;
    private ChoiceCard _modeCard = null!;
    private ModeWindow _modes = null!;
    private ModeOption _mode = ModeOption.All[0];
    private PawnShowcase _showcase = null!;
    private Control _notice = null!;
    private Label _error = null!;
    private Label _status = null!;
    private Button _fixLoadout = null!;

    public void Initialize(IServiceProvider services)
    {
        _navigator = services.GetRequiredService<IScreenNavigator>();
        _session = services.GetRequiredService<ISessionClient>();
        _loadout = services.GetRequiredService<ILoadoutClient>();
        _events = services.GetRequiredService<IClientEventBus>();
        _audio = services.GetRequiredService<MenuAudio>();
        _search = ActivatorUtilities.CreateInstance<MatchSearch>(services);
    }

    public override void _Ready()
    {
        _pager = GetNode<TabPager>("%Pager");
        _loadoutMount = GetNode<Control>("%LoadoutMount");
        _settingsMount = GetNode<Control>("%SettingsPage");
        _overlay = GetNode<SearchOverlay>("%SearchOverlay");
        _showcase = GetNode<PawnShowcase>("%Showcase");
        _modeCard = GetNode<ChoiceCard>("%Mode");
        _modes = GetNode<ModeWindow>("%Modes");
        _notice = GetNode<Control>("%Notice");
        _error = GetNode<Label>("%Error");
        _status = GetNode<Label>("%Status");
        _fixLoadout = GetNode<Button>("%FixLoadout");
        _tabs = [GetNode<MenuTab>("%LoadoutTab"), GetNode<MenuTab>("%BattleTab"), GetNode<MenuTab>("%SettingsTab")];

        var name = _session.CurrentPlayer?.DisplayName ?? "";
        GetNode<Label>("%PlayerName").Text = name;
        GetNode<Label>("%Initial").Text = name.Length > 0 ? name[..1].ToUpperInvariant() : "";

        // Before mounting: buttons of other modules make their own sounds.
        _audio.Attach(this);
        _navigator.MountTab(ScreenId.Loadout, _loadoutMount.GetPath());
        _navigator.MountTab(ScreenId.Settings, _settingsMount.GetPath());

        for (var i = 0; i < _tabs.Length; i++)
        {
            var index = i;
            _tabs[i].Pressed += () => _pager.GoTo(index);
        }
        _pager.PageChanged += OnPageChanged;
        _pager.GoTo(BattleTab, animate: false);

        GetNode<Button>("%Play").Pressed += async () =>
        {
            if (_mode.Mode is { } mode) await _search.StartAsync(mode);
        };
        _modeCard.ShowMark(UiNames.IconExpand);
        _modeCard.ShowMode(_mode);
        _modeCard.Pressed += () => _modes.Open(_mode);
        _modes.Chosen += mode => _modeCard.ShowMode(_mode = mode);
        _overlay.CancelPressed += async () => await _search.CancelAsync();
        _fixLoadout.Pressed += () => _pager.GoTo(LoadoutTab);
        _search.Changed += OnSearchChanged;
        _connection = _events.Subscribe<ConnectionStateChanged>(e =>
            _status.Text = e.State == ConnectionState.Reconnecting ? "menu.home.reconnecting" : "menu.home.guest");
    }

    public bool HandleBackButton()
    {
        if (_search.State != SearchState.Idle)
        {
            // Does nothing when the search is already being cancelled or a match was found.
            _ = _search.CancelAsync();
            return true;
        }

        if (_modes.Visible)
        {
            _modes.Close();
            return true;
        }

        // The page may have something open that has to be closed first.
        var mount = _pager.Page switch { LoadoutTab => _loadoutMount, SettingsTab => _settingsMount, _ => null };
        if (mount?.GetChildren().OfType<IBackButtonHandler>().Any(page => page.HandleBackButton()) == true)
            return true;

        if (_pager.Page == BattleTab) return false;
        _pager.GoTo(BattleTab);
        return true;
    }

    public override void _Process(double delta)
    {
        if (_overlay.Visible) _overlay.ShowTime(_search.Elapsed, _search.IsSlow);
    }

    public override void _ExitTree()
    {
        _closed.Cancel();
        _connection?.Dispose();
        _search.Dispose();
    }

    private void OnPageChanged(int page)
    {
        for (var i = 0; i < _tabs.Length; i++) _tabs[i].SetChosen(i == page);
        if (page != BattleTab) _search.ClearError();
        // The player may have just changed the loadout in the other tab.
        else RefreshShowcase();
    }

    private async void RefreshShowcase()
    {
        var result = await _loadout.GetLoadoutAsync(_closed.Token);
        if (!_closed.IsCancellationRequested && result.IsSuccess) _showcase.ShowPawns(result.Value.Loadout.Pawns);
    }

    private void OnSearchChanged()
    {
        var active = _search.State != SearchState.Idle;
        _overlay.Visible = active;
        _pager.SwipeEnabled = !active;
        _overlay.ShowState(_search.State, _search.Error);

        // During a search the overlay shows the error.
        _notice.Visible = !active && _search.Error is not null;
        _error.Text = _search.Error is { } error ? $"error.{error.Code}" : "";
        _fixLoadout.Visible = _search.Error?.Code is ErrorCode.LoadoutIncomplete
            or ErrorCode.LoadoutDuplicatePawn or ErrorCode.PawnNotOwned or ErrorCode.CommanderNotOwned;

        if (_search.State != SearchState.Found) return;
        _audio.StopMusic();
        _navigator.Show(ScreenId.Match);
    }
}
