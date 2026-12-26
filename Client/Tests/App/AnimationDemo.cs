using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.Menu;
using Runepawn.Client.Tests.LoadoutView;
using Runepawn.Client.Tests.MatchView;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.App;

/// <summary>
/// Plays the animations of the menu one after another, on the real screens without a server, and quits. To film it:
/// <c>godot --path Client --write-movie /tmp/menu.avi --fixed-fps 30 res://Tests/App/animation_demo.tscn -- --lang=pl</c>.
/// <c>--part=friends</c> shows a room of friends and the search for four players instead. The film has the size of the
/// window from the project settings. The animations of a match are filmed with <c>match_demo.tscn</c>.
/// </summary>
internal sealed partial class AnimationDemo : Control
{
    private const string SettingsPath = "user://animation_demo.cfg";

    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));
    private readonly Menu.ManualTime _time = new();
    private readonly FakeMatchServer _matches = new();
    private readonly Control _host = new() { Name = "Host" };
    private Menu.FakeServer _server = null!;
    private ServiceProvider _services = null!;
    private ScreenNavigator _navigator = null!;

    public override void _Ready() => _ = RunAsync();

    public override void _Process(double delta)
    {
        _time.Advance(TimeSpan.FromSeconds(delta));
        _events.Pump();
    }

    private async Task RunAsync()
    {
        try
        {
            Prepare();
            _navigator.Show(ScreenId.Loading);
            await Seconds(2.5);
            await (CommandLine.Value("part") == "friends" ? PlayFriendsAsync() : PlayMenuAsync());
            GetTree().Quit();
        }
        catch (Exception exception)
        {
            GD.PushError(exception.ToString());
            GetTree().Quit(1);
        }
    }

    private void Prepare()
    {
        AddChild(_host);
        _host.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var fade = new ScreenFade();
        AddChild(fade);

        var collection = new ServiceCollection();
        var registry = new ModuleRegistry(collection, new Uri("http://localhost"));
        registry.AddTranslations("res://App/Translations");
        registry.AddTranslations("res://Ui/Translations");
        ClientModules.AddAll(registry);
        _navigator = new ScreenNavigator(_host, registry.Screens, () => _services, fade);
        var localizer = new Localizer();
        localizer.Load(registry.TranslationFolders);

        _server = new Menu.FakeServer(_events) { CurrentPlayer = Menu.FakeServer.Player };
        var loadouts = new FakeLoadoutClient();
        FakeServices.AddMorePawns(loadouts);
        FakeServices.AddSets(loadouts);
        _services = collection
            .AddSingleton<IClientEventBus>(_events)
            .AddSingleton<IScreenNavigator>(_navigator)
            .AddSingleton<ILocalizer>(localizer)
            .AddSingleton<ISessionClient>(_server)
            .AddSingleton<IMatchmakingClient>(_server)
            .AddSingleton<IRoomClient>(_server)
            .AddSingleton<ILoadoutClient>(loadouts)
            .AddSingleton<IEconomyClient>(new DemoEconomy())
            .AddSingleton<IProfileClient>(new ProfileView.FakeServer())
            .AddSingleton<IMatchClient>(_matches)
            .AddSingleton<TimeProvider>(_time)
            .AddSingleton(new MenuStorage(SettingsPath))
            .BuildServiceProvider();
        _services.GetRequiredService<MatchEarnings>();
        Localizer.Use(CommandLine.Value("lang") == "pl" ? Language.Polish : Language.English);
    }

    private async Task PlayMenuAsync()
    {
        Press("Mode");
        await Seconds(1.2);
        _navigator.HandleBackButton();
        await Seconds(0.8);

        Press("Player");
        await Seconds(1.5);
        _navigator.HandleBackButton();
        await Seconds(0.8);

        _events.Publish(new TabRequested(ScreenId.Loadout));
        await Seconds(1);
        PressIn("Places", 2);
        await Seconds(1);
        Press("Action");
        await Seconds(1);
        PressIn("PawnGrid", 8);
        await Seconds(1);
        Press("Action");
        await Seconds(1.5);

        _events.Publish(new TabRequested(ScreenId.Home));
        _navigator.HandleBackButton();
        await Seconds(0.8);
        _events.Publish(new MatchRewarded(MatchId.New(),
            [new Reward(RewardReason.Match, 200, 0), new Reward(RewardReason.LevelUp, 100, 10)], 175, DemoEconomy.Wallet, new PlayerLevel(8, 20, 600)));
        await Seconds(5.2);

        Press("Play");
        await Seconds(2);
        await FindMatchAsync();
    }

    private async Task PlayFriendsAsync()
    {
        var friend = Menu.FakeServer.Friend;
        var bartek = new PlayerSummary(PlayerId.New(), "Bartek");
        Choose(GameMode.Friends);
        Press("Play");
        await Seconds(1);
        PressIn("CreateRoom");
        await Seconds(1.5);
        Press("CopyCode");
        await Seconds(1.2);

        var room = Menu.FakeServer.OwnRoom();
        await Change(room with { Members = [.. room.Members, new(friend, RoomMemberState.NotReady)] });
        await Change(room with { Members = [.. room.Members, new(friend, RoomMemberState.NotReady), new(bartek, RoomMemberState.NotReady)] });
        Press("AddBot");
        await Seconds(1.2);
        await Change(room with { Members = [.. room.Members, new(friend, RoomMemberState.Ready), new(bartek, RoomMemberState.NotReady)], Bots = 1 });
        await Change(room with { Members = [.. room.Members, new(friend, RoomMemberState.Ready), new(bartek, RoomMemberState.Ready)], Bots = 1, CanStart = true });
        Press("LeaveRoom");
        await Seconds(1.2);

        Choose(GameMode.FourPlayers);
        Press("Play");
        await Seconds(0.8);
        PlayerSummary own = Menu.FakeServer.Player;
        await Search([own, friend], null);
        _time.Advance(TimeSpan.FromSeconds(10));
        await Search([own, friend, bartek], []);
        await Search([own, friend, bartek], [friend.Player]);
        await Search([own, friend, bartek], [friend.Player, own.Player]);
        await FindMatchAsync();

        async Task Change(Room next)
        {
            _server.SendRoom(next);
            await Seconds(1.2);
        }

        async Task Search(PlayerSummary[] players, PlayerId[]? ready)
        {
            _events.Publish(new SearchProgress(players, 4, ready, 20_000));
            await Seconds(1.2);
        }

        void Choose(GameMode mode)
        {
            var modes = _host.FindChildren("Modes", owned: false).OfType<ModeWindow>().Single();
            modes.Open(new ModeChoice(ModeOption.All.Single(option => option.Mode == mode), 1));
            PressIn("ChooseMode");
        }
    }

    private async Task FindMatchAsync()
    {
        var snapshot = (MatchSnapshot)RecordedMatch.Load(ProjectSettings.GlobalizePath("res://Tests/MatchView"), 0)[0];
        _matches.Active = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(snapshot.Match));
        _matches.OnJoin = () => _events.Publish(snapshot);
        _events.Publish(new MatchReady(snapshot.Match));
        await Seconds(7);
    }

    /// <summary>Presses the button with this name that can be seen.</summary>
    private void Press(string name) => _host.FindChildren(name, nameof(Button), owned: false).Cast<Button>().Last(button => button.IsVisibleInTree())
        .EmitSignal(BaseButton.SignalName.Pressed);

    private void PressIn(string window) => ((Button)_host.FindChildren(window, owned: false).Single()).EmitSignal(BaseButton.SignalName.Pressed);

    private void PressIn(string list, int index) => _host.FindChildren(list, owned: false).Cast<Control>().Last(control => control.IsVisibleInTree()).GetChild(index).EmitSignal(BaseButton.SignalName.Pressed);

    private async Task Seconds(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>Has a wallet and sells nothing.</summary>
    private sealed class DemoEconomy : IEconomyClient
    {
        public static readonly Wallet Wallet = new(1250, 40);
        private static readonly PlayerLevel Level = new(8, 20, 600);
        private static readonly Task<Result<ShopResponse>> Shop = Task.FromResult(Result<ShopResponse>.Ok(new ShopResponse(Wallet, Level, [], [], [], [], null, 3_600_000)));

        public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<WalletResponse>.Ok(new WalletResponse(Wallet, Level)));
        public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default) => Shop;
        public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) => Shop;
        public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) => Shop;
        public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) => Shop;
        public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) => Shop;
    }
}
