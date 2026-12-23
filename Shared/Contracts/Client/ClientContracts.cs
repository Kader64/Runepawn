using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Client;

/// <summary>Fakt ogłaszany między modułami klienta. Należą do nich też wszystkie <see cref="ServerMessage"/>.</summary>
public interface IClientEvent;

/// <summary>
/// Szyna zdarzeń klienta, implementowana przez App. Odbiorcy są wołani po kolei w głównym wątku Godota,
/// także gdy <see cref="Publish"/> wywołano z innego wątku.
/// </summary>
public interface IClientEventBus
{
    /// <summary>Doręcza zdarzenie według rzeczywistego typu obiektu.</summary>
    void Publish(IClientEvent clientEvent);

    /// <summary>Subskrypcja dokładnie typu <typeparamref name="TEvent"/>. <c>Dispose</c> ją kończy.</summary>
    IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent;
}

public enum ScreenId
{
    Loading,
    Login,
    /// <summary>Menu główne z dolnym paskiem.</summary>
    Home,
    Loadout,
    Settings,
    Match,
}

/// <summary>
/// Implementuje główny węzeł sceny każdego ekranu. App tworzy scenę i woła <see cref="Initialize"/>
/// przed dodaniem jej do drzewa. Moduł pobiera stąd interfejsy z kontraktów.
/// </summary>
public interface IScreen
{
    void Initialize(IServiceProvider services);
}

/// <summary>Implementuje App. Tylko App zna ścieżki scen.</summary>
public interface IScreenNavigator
{
    ScreenId Current { get; }

    void Show(ScreenId screen);

    /// <summary>Wstawia ekran innego modułu jako zakładkę, np. Loadout do menu głównego.</summary>
    /// <param name="containerNodePath">Bezwzględna ścieżka węzła, który przyjmie ekran.</param>
    void MountTab(ScreenId screen, string containerNodePath);
}

/// <summary>Teksty PL/EN. Implementuje App.</summary>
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
public sealed record ClientSettings(float MusicVolume, float EffectsVolume, Language Language);

/// <summary>Ustawienia zapisane na urządzeniu. Implementuje Menu.</summary>
public interface ISettingsStore
{
    ClientSettings Current { get; }

    /// <summary>Zapisuje i publikuje <see cref="SettingsChanged"/>.</summary>
    void Save(ClientSettings settings);
}

/// <summary>App zmienia wtedy język.</summary>
public sealed record SettingsChanged(ClientSettings Settings) : IClientEvent;

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting,
}

/// <summary>Publikuje Network.</summary>
public sealed record ConnectionStateChanged(ConnectionState State) : IClientEvent;

/// <summary>Publikuje Network, gdy tokenu nie da się odświeżyć. Klient wraca do ekranu logowania.</summary>
public sealed record SessionExpired : IClientEvent;

/// <summary>
/// Logowanie. Implementuje Network, które przechowuje sekret urządzenia i tokeny oraz samo je odświeża.
/// Metody interfejsów Network nie rzucają wyjątku przy braku sieci, tylko zwracają <see cref="ErrorCode.NoConnection"/>.
/// </summary>
public interface ISessionClient
{
    /// <summary>Zalogowany gracz albo <c>null</c>.</summary>
    PlayerSummary? CurrentPlayer { get; }

    Task<Result<PlayerSummary>> LoginAsGuestAsync(CancellationToken cancellationToken = default);
    Task<Result> LogoutAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implementuje Network.</summary>
public interface ILoadoutClient
{
    Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, CancellationToken cancellationToken = default);
}

/// <summary>Implementuje Network. Przebieg szukania przychodzi szyną jako <see cref="ServerMessage"/>.</summary>
public interface IMatchmakingClient
{
    Task<Result> JoinQueueAsync(GameMode mode, CancellationToken cancellationToken = default);
    Task<Result> LeaveQueueAsync(CancellationToken cancellationToken = default);
}

/// <summary>Implementuje Network. Stan i zdarzenia meczu przychodzą szyną jako <see cref="ServerMessage"/>.</summary>
public interface IMatchClient
{
    /// <summary>Mecz, do którego należy wrócić po starcie aplikacji.</summary>
    Task<Result<Match.ActiveMatchResponse>> GetActiveMatchAsync(CancellationToken cancellationToken = default);
    Task<Result> JoinMatchAsync(MatchId match, CancellationToken cancellationToken = default);
    Task<Result> SubmitActionAsync(MatchId match, long actionNumber, GameAction action, CancellationToken cancellationToken = default);
    Task<Result> ConfirmPresenceAsync(MatchId match, CancellationToken cancellationToken = default);
}
