using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Contracts.Client;

/// <summary>Fact announced between client modules. Every <see cref="ServerMessage"/> is one too.</summary>
public interface IClientEvent;

/// <summary>
/// Client event bus, implemented by App. Handlers are called one by one on Godot's main thread,
/// even when <see cref="Publish"/> was called from another thread.
/// </summary>
public interface IClientEventBus
{
    /// <summary>Delivers the event by the object's runtime type.</summary>
    void Publish(IClientEvent clientEvent);

    /// <summary>Subscribes to exactly the type <typeparamref name="TEvent"/>. <c>Dispose</c> ends the subscription.</summary>
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent;
}

public enum ScreenId
{
    Loading,
    Login,
    /// <summary>Main menu with the bottom bar.</summary>
    Home,
    Loadout,
    Shop,
    Settings,
    /// <summary>The player's own profile, opened over the main menu.</summary>
    Profile,
    Match,
}

/// <summary>
/// Implemented by the root node of every screen's scene. App creates the scene and calls <see cref="Initialize"/>
/// before adding it to the tree. The module gets the contract interfaces from here.
/// </summary>
public interface IScreen
{
    void Initialize(IServiceProvider services);
}

/// <summary>
/// Optional, implemented next to <see cref="IScreen"/> by a screen that reacts to the Android back button.
/// App asks only the current screen, on Godot's main thread. A screen with mounted tabs decides for them.
/// </summary>
public interface IBackButtonHandler
{
    /// <summary>
    /// Returns <c>true</c> when the screen handled the press, e.g. closed a tab or cancelled a search.
    /// On <c>false</c>, or when the screen does not implement this interface, App does its default action.
    /// </summary>
    bool HandleBackButton();
}

/// <summary>Implemented by App. Only App knows the scene paths.</summary>
public interface IScreenNavigator
{
    ScreenId Current { get; }

    void Show(ScreenId screen);

    /// <summary>Inserts another module's screen as a tab, e.g. Loadout into the main menu.</summary>
    /// <param name="containerNodePath">Absolute path of the node that will hold the screen.</param>
    void MountTab(ScreenId screen, string containerNodePath);
}

/// <summary>Published by a screen that is a tab, to open another tab of the main menu, e.g. Loadout after a purchase. The
/// profile lies over the tabs, and <see cref="ScreenId.Home"/> closes it. Handled by Menu.</summary>
public sealed record TabRequested(ScreenId Tab) : IClientEvent;

/// <summary>The server has saved the loadout that plays in the next match. It may be incomplete. Published by LoadoutView, so that Menu knows at once.</summary>
public sealed record LoadoutSaved(PlayerLoadout Loadout) : IClientEvent;

/// <summary>The player has a new name. Published by Network, which already has it in <see cref="ISessionClient.CurrentPlayer"/>.</summary>
public sealed record NameChanged(string Name) : IClientEvent;

/// <summary>PL/EN texts. Implemented by App.</summary>
public interface ILocalizer
{
    string Translate(string key, params object[] args);
}

public enum Language
{
    Polish,
    English,
}

/// <param name="MusicVolume">0–1</param>
/// <param name="EffectsVolume">0–1</param>
/// <param name="AutoMove">The game makes a move for the player when nothing else can be chosen.</param>
public sealed record ClientSettings(float MusicVolume, float EffectsVolume, Language Language, bool AutoMove = false);

/// <summary>Settings stored on the device. Implemented by Menu.</summary>
public interface ISettingsStore
{
    ClientSettings Current { get; }

    /// <summary>Saves and publishes <see cref="SettingsChanged"/>.</summary>
    void Save(ClientSettings settings);
}

/// <summary>App then changes the language.</summary>
public sealed record SettingsChanged(ClientSettings Settings) : IClientEvent;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting,
}

/// <summary>Published by Network.</summary>
public sealed record ConnectionStateChanged(ConnectionState State) : IClientEvent;

/// <summary>Published by Network when the token cannot be refreshed. The client returns to the login screen.</summary>
public sealed record SessionExpired : IClientEvent;

/// <summary>
/// Login. Implemented by Network, which stores the device secret and tokens and refreshes them itself.
/// The methods of Network's interfaces do not throw when offline, they return <see cref="ErrorCode.NoConnection"/>.
/// </summary>
public interface ISessionClient
{
    /// <summary>The logged in player or <c>null</c>.</summary>
    PlayerSummary? CurrentPlayer { get; }

    Task<Result<PlayerSummary>> LoginAsGuestAsync(CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implemented by Network.</summary>
public interface ILoadoutClient
{
    Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default);
    /// <param name="number">As in <see cref="SaveLoadoutRequest"/>.</param>
    Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default);
}

/// <summary>Implemented by Network. The rewards of a match arrive on the bus as <see cref="MatchRewarded"/>.</summary>
public interface IEconomyClient
{
    Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default);
    /// <param name="amount">The price shown to the player.</param>
    Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default);
    /// <param name="amount">The price shown to the player.</param>
    Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default);
    /// <param name="runes">The price shown to the player.</param>
    Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default);
}

/// <summary>The player's own profile. Implemented by Network.</summary>
public interface IProfileClient
{
    Task<Result<ProfileResponse>> GetProfileAsync(CancellationToken cancellationToken = default);
    /// <summary>Also publishes <see cref="NameChanged"/>.</summary>
    Task<Result<ProfileResponse>> ChangeNameAsync(string name, CancellationToken cancellationToken = default);
    Task<Result<StatisticsResponse>> GetStatisticsAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implemented by Network. Search progress arrives on the bus as <see cref="ServerMessage"/>.</summary>
public interface IMatchmakingClient
{
    /// <param name="bots">As in <see cref="JoinQueueRequest"/>.</param>
    Task<Result> JoinQueueAsync(GameMode mode, int bots = 0, CancellationToken cancellationToken = default);
    Task<Result> LeaveQueueAsync(CancellationToken cancellationToken = default);
    /// <summary>As <see cref="StartNowRequest"/>.</summary>
    Task<Result> StartNowAsync(CancellationToken cancellationToken = default);
    Task<Result<LeavePenaltyResponse>> GetLeavePenaltyAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Rooms for matches with friends. Implemented by Network. The room arrives on the bus as <see cref="RoomChanged"/>, after every
/// change and every time the connection opens.
/// </summary>
public interface IRoomClient
{
    Task<Result> CreateRoomAsync(CancellationToken cancellationToken = default);
    Task<Result> JoinRoomAsync(string code, CancellationToken cancellationToken = default);
    Task<Result> LeaveRoomAsync(CancellationToken cancellationToken = default);
    Task<Result> SetReadyAsync(bool ready, CancellationToken cancellationToken = default);
    /// <param name="bots">As in <see cref="SetRoomBotsRequest"/>.</param>
    Task<Result> SetBotsAsync(int bots, CancellationToken cancellationToken = default);
    Task<Result> RemovePlayerAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result> StartRoomAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implemented by Network. Match state and events arrive on the bus as <see cref="ServerMessage"/>.</summary>
public interface IMatchClient
{
    /// <summary>The match to return to after the app starts.</summary>
    Task<Result<Match.ActiveMatchResponse>> GetActiveMatchAsync(CancellationToken cancellationToken = default);
    Task<Result> JoinMatchAsync(MatchId match, CancellationToken cancellationToken = default);
    Task<Result> SubmitActionAsync(MatchId match, long actionNumber, GameAction action, CancellationToken cancellationToken = default);
    Task<Result> ConfirmPresenceAsync(MatchId match, CancellationToken cancellationToken = default);
    /// <summary>
    /// Leaves for good. <see cref="ErrorCode.MatchAlreadyEnded"/> also means that the player is out of the match.
    /// </summary>
    Task<Result> LeaveMatchAsync(MatchId match, CancellationToken cancellationToken = default);
}
