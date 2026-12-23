namespace Runepawn.Contracts.Common;

/// <summary>Adresy REST. Poza <see cref="GuestLogin"/> i <see cref="Refresh"/> wymagają nagłówka <c>Authorization: Bearer</c>.</summary>
public static class ApiRoutes
{
    public const string Prefix = "/api/v1";

    /// <summary>POST <c>GuestLoginRequest</c> → <c>AuthResponse</c></summary>
    public const string GuestLogin = Prefix + "/auth/guest";
    /// <summary>POST <c>RefreshTokenRequest</c> → <c>AuthResponse</c></summary>
    public const string Refresh = Prefix + "/auth/refresh";
    /// <summary>POST <c>LogoutRequest</c> → 204</summary>
    public const string Logout = Prefix + "/auth/logout";

    /// <summary>GET → <c>CatalogResponse</c></summary>
    public const string Catalog = Prefix + "/catalog";
    /// <summary>GET → <c>CollectionResponse</c></summary>
    public const string Collection = Prefix + "/collection";
    /// <summary>GET → <c>LoadoutResponse</c>, PUT <c>SaveLoadoutRequest</c> → <c>LoadoutResponse</c></summary>
    public const string Loadout = Prefix + "/loadout";

    /// <summary>GET → <c>ActiveMatchResponse</c></summary>
    public const string ActiveMatch = Prefix + "/matches/active";

    public const string Health = "/health";
}

/// <summary>
/// Jeden hub SignalR dla matchmakingu i meczu. Token idzie w parametrze <c>access_token</c>.
/// Każda metoda serwera zwraca <see cref="HubReply"/>.
/// </summary>
public static class GameHub
{
    public const string Route = "/hubs/game";

    // Klient → serwer
    /// <summary>Argument: <c>JoinQueueRequest</c></summary>
    public const string JoinQueue = "JoinQueue";
    /// <summary>Argument: <c>LeaveQueueRequest</c></summary>
    public const string LeaveQueue = "LeaveQueue";
    /// <summary>Argument: <c>JoinMatchRequest</c>. Stan meczu przychodzi potem jako <c>MatchSnapshot</c>.</summary>
    public const string JoinMatch = "JoinMatch";
    /// <summary>Argument: <c>SubmitActionRequest</c></summary>
    public const string SubmitAction = "SubmitAction";
    /// <summary>Argument: <c>ConfirmPresenceRequest</c></summary>
    public const string ConfirmPresence = "ConfirmPresence";

    // Serwer → klient
    /// <summary>Jedyna metoda wołana na kliencie. Argument: <c>ServerEnvelope</c></summary>
    public const string Receive = "Receive";
}

/// <summary>Odpowiedź na wywołanie metody huba. <see cref="Error"/> równe <c>null</c> oznacza przyjęcie.</summary>
public sealed record HubReply(Error? Error) : Message;
