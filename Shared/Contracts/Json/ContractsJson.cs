using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Json;

/// <summary>Jedyne ustawienia JSON w projekcie. Serwer i klient muszą używać tych samych.</summary>
public static class ContractsJson
{
    /// <summary>Gotowe opcje dla klienta REST, zapisu stanu i testów. Tylko do odczytu.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>Ustawia istniejące opcje, np. SignalR albo ASP.NET Core, zachowując ich własne typy.</summary>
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

/// <summary>Każdy nowy komunikat REST lub SignalR trzeba tu dopisać. Pilnuje tego test.</summary>
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(HubReply))]
[JsonSerializable(typeof(ServerEnvelope))]
[JsonSerializable(typeof(GuestLoginRequest))]
[JsonSerializable(typeof(RefreshTokenRequest))]
[JsonSerializable(typeof(LogoutRequest))]
[JsonSerializable(typeof(AuthResponse))]
[JsonSerializable(typeof(CatalogResponse))]
[JsonSerializable(typeof(CollectionResponse))]
[JsonSerializable(typeof(LoadoutResponse))]
[JsonSerializable(typeof(SaveLoadoutRequest))]
[JsonSerializable(typeof(JoinQueueRequest))]
[JsonSerializable(typeof(LeaveQueueRequest))]
[JsonSerializable(typeof(JoinMatchRequest))]
[JsonSerializable(typeof(SubmitActionRequest))]
[JsonSerializable(typeof(ConfirmPresenceRequest))]
[JsonSerializable(typeof(ActiveMatchResponse))]
[JsonSerializable(typeof(GameState))]
[JsonSerializable(typeof(MatchSetup))]
internal sealed partial class ContractsJsonContext : JsonSerializerContext;
