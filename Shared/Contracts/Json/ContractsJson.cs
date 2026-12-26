using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Contracts.Json;

/// <summary>The only JSON settings in the project. The server and the client must use the same ones.</summary>
public static class ContractsJson
{
    /// <summary>Ready-made options for the REST client, state persistence and tests. Read-only.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>Configures existing options, e.g. those of SignalR or ASP.NET Core, keeping their own types.</summary>
    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = false;
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.AllowOutOfOrderMetadataProperties = true;
        options.TypeInfoResolverChain.Insert(0, ContractsJsonContext.Default);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions();
        Configure(options);
        options.MakeReadOnly();
        return options;
    }
}

/// <summary>Every new REST or SignalR message must be added here. A test enforces it.</summary>
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(HubReply))]
[JsonSerializable(typeof(ServerEnvelope))]
[JsonSerializable(typeof(GuestLoginRequest))]
[JsonSerializable(typeof(RefreshTokenRequest))]
[JsonSerializable(typeof(LogoutRequest))]
[JsonSerializable(typeof(AuthResponse))]
[JsonSerializable(typeof(ProfileResponse))]
[JsonSerializable(typeof(ChangeNameRequest))]
[JsonSerializable(typeof(StatisticsResponse))]
[JsonSerializable(typeof(CatalogResponse))]
[JsonSerializable(typeof(CollectionResponse))]
[JsonSerializable(typeof(LoadoutResponse))]
[JsonSerializable(typeof(SaveLoadoutRequest))]
[JsonSerializable(typeof(WalletResponse))]
[JsonSerializable(typeof(ShopResponse))]
[JsonSerializable(typeof(BuyPawnRequest))]
[JsonSerializable(typeof(BuyCommanderRequest))]
[JsonSerializable(typeof(BuySetRequest))]
[JsonSerializable(typeof(TakeGiftRequest))]
[JsonSerializable(typeof(JoinQueueRequest))]
[JsonSerializable(typeof(LeaveQueueRequest))]
[JsonSerializable(typeof(StartNowRequest))]
[JsonSerializable(typeof(CreateRoomRequest))]
[JsonSerializable(typeof(JoinRoomRequest))]
[JsonSerializable(typeof(LeaveRoomRequest))]
[JsonSerializable(typeof(SetReadyRequest))]
[JsonSerializable(typeof(SetRoomBotsRequest))]
[JsonSerializable(typeof(RemoveFromRoomRequest))]
[JsonSerializable(typeof(StartRoomRequest))]
[JsonSerializable(typeof(JoinMatchRequest))]
[JsonSerializable(typeof(SubmitActionRequest))]
[JsonSerializable(typeof(ConfirmPresenceRequest))]
[JsonSerializable(typeof(LeaveMatchRequest))]
[JsonSerializable(typeof(ActiveMatchResponse))]
[JsonSerializable(typeof(LeavePenaltyResponse))]
[JsonSerializable(typeof(GameState))]
[JsonSerializable(typeof(MatchSetup))]
internal sealed partial class ContractsJsonContext : JsonSerializerContext;
