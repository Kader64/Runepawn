using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Matchmaking;

[JsonConverter(typeof(JsonStringEnumConverter<GameMode>))]
public enum GameMode
{
    Duel1v1,
}

public sealed record JoinQueueRequest(GameMode Mode) : Message;

public sealed record LeaveQueueRequest : Message;

/// <summary>Wysyła Matchmaking po wejściu do kolejki. Czas szukania klient liczy od odebrania.</summary>
public sealed record SearchStarted(GameMode Mode) : ServerMessage;

/// <summary>Wysyła Matchmaking po anulowaniu przez gracza.</summary>
public sealed record SearchCancelled : ServerMessage;

/// <summary>Wysyła Matchmaking, gdy szukanie przerwał błąd.</summary>
public sealed record SearchFailed(Error Error) : ServerMessage;

/// <summary>
/// Implementuje Matchmaking, woła Host. Rozłączenie przychodzi jako zdarzenie <c>PlayerDisconnected</c>.
/// Od <c>MatchFound</c> do <c>MatchCompleted</c> lub <c>MatchCreationFailed</c> gracz nie może wejść do kolejki.
/// </summary>
public interface IMatchmakingService
{
    Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken = default);
    Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken = default);
}
