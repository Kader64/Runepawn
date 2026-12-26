namespace Runepawn.Contracts.Common;

/// <summary>REST routes. All except <see cref="GuestLogin"/>, <see cref="Refresh"/> and <see cref="Health"/> require the <c>Authorization: Bearer</c> header.</summary>
public static class ApiRoutes
{
    public const string Prefix = "/api/v1";

    /// <summary>POST <c>GuestLoginRequest</c> → <c>AuthResponse</c></summary>
    public const string GuestLogin = Prefix + "/auth/guest";
    /// <summary>POST <c>RefreshTokenRequest</c> → <c>AuthResponse</c></summary>
    public const string Refresh = Prefix + "/auth/refresh";
    /// <summary>POST <c>LogoutRequest</c> → 204</summary>
    public const string Logout = Prefix + "/auth/logout";

    /// <summary>GET → <c>ProfileResponse</c></summary>
    public const string Profile = Prefix + "/profile";
    /// <summary>PUT <c>ChangeNameRequest</c> → <c>ProfileResponse</c></summary>
    public const string ProfileName = Profile + "/name";
    /// <summary>GET → <c>StatisticsResponse</c></summary>
    public const string Statistics = Profile + "/statistics";

    /// <summary>GET → <c>CatalogResponse</c></summary>
    public const string Catalog = Prefix + "/catalog";
    /// <summary>GET → <c>CollectionResponse</c></summary>
    public const string Collection = Prefix + "/collection";
    /// <summary>GET → <c>LoadoutResponse</c>, PUT <c>SaveLoadoutRequest</c> → <c>LoadoutResponse</c></summary>
    public const string Loadout = Prefix + "/loadout";

    /// <summary>GET → <c>WalletResponse</c></summary>
    public const string Wallet = Prefix + "/wallet";
    /// <summary>GET → <c>ShopResponse</c></summary>
    public const string Shop = Prefix + "/shop";
    /// <summary>POST <c>BuyPawnRequest</c> → <c>ShopResponse</c></summary>
    public const string BuyPawn = Shop + "/pawns";
    /// <summary>POST <c>BuyCommanderRequest</c> → <c>ShopResponse</c></summary>
    public const string BuyCommander = Shop + "/commanders";
    /// <summary>POST <c>BuySetRequest</c> → <c>ShopResponse</c></summary>
    public const string BuySet = Shop + "/sets";
    /// <summary>POST <c>TakeGiftRequest</c> → <c>ShopResponse</c></summary>
    public const string TakeGift = Shop + "/gift";

    /// <summary>GET → <c>ActiveMatchResponse</c></summary>
    public const string ActiveMatch = Prefix + "/matches/active";
    /// <summary>GET → <c>LeavePenaltyResponse</c></summary>
    public const string LeavePenalty = Prefix + "/matches/leave-penalty";

    public const string Health = "/health";
}

/// <summary>
/// One SignalR hub for matchmaking and the match. The token is sent in the <c>access_token</c> parameter.
/// Every server method returns <see cref="HubReply"/>.
/// </summary>
public static class GameHub
{
    public const string Route = "/hubs/game";

    // Client → server
    /// <summary>Argument: <c>JoinQueueRequest</c></summary>
    public const string JoinQueue = "JoinQueue";
    /// <summary>Argument: <c>LeaveQueueRequest</c></summary>
    public const string LeaveQueue = "LeaveQueue";
    /// <summary>Argument: <c>StartNowRequest</c></summary>
    public const string StartNow = "StartNow";
    /// <summary>Argument: <c>CreateRoomRequest</c>. The room then arrives as <c>RoomChanged</c>, also after the other calls about it.</summary>
    public const string CreateRoom = "CreateRoom";
    /// <summary>Argument: <c>JoinRoomRequest</c></summary>
    public const string JoinRoom = "JoinRoom";
    /// <summary>Argument: <c>LeaveRoomRequest</c></summary>
    public const string LeaveRoom = "LeaveRoom";
    /// <summary>Argument: <c>SetReadyRequest</c></summary>
    public const string SetReady = "SetReady";
    /// <summary>Argument: <c>SetRoomBotsRequest</c></summary>
    public const string SetRoomBots = "SetRoomBots";
    /// <summary>Argument: <c>RemoveFromRoomRequest</c></summary>
    public const string RemoveFromRoom = "RemoveFromRoom";
    /// <summary>Argument: <c>StartRoomRequest</c></summary>
    public const string StartRoom = "StartRoom";
    /// <summary>Argument: <c>JoinMatchRequest</c>. The match state then arrives as <c>MatchSnapshot</c>.</summary>
    public const string JoinMatch = "JoinMatch";
    /// <summary>Argument: <c>SubmitActionRequest</c></summary>
    public const string SubmitAction = "SubmitAction";
    /// <summary>Argument: <c>ConfirmPresenceRequest</c></summary>
    public const string ConfirmPresence = "ConfirmPresence";
    /// <summary>Argument: <c>LeaveMatchRequest</c></summary>
    public const string LeaveMatch = "LeaveMatch";

    // Server → client
    /// <summary>The only method called on the client. Argument: <c>ServerEnvelope</c></summary>
    public const string Receive = "Receive";
}

/// <summary>Reply to a hub method call. A <c>null</c> <see cref="Error"/> means it was accepted.</summary>
public sealed record HubReply(Error? Error) : Message;
