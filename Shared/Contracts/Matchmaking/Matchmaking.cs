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

/// <summary>Sent by Matchmaking after joining the queue. The client counts the search time from receiving it.</summary>
public sealed record SearchStarted(GameMode Mode) : ServerMessage;

/// <summary>Sent by Matchmaking after the player cancels.</summary>
public sealed record SearchCancelled : ServerMessage;

/// <summary>Sent by Matchmaking when an error stopped the search.</summary>
public sealed record SearchFailed(Error Error) : ServerMessage;

/// <summary>
/// Implemented by Matchmaking, called by Host. A disconnection arrives as the <c>PlayerDisconnected</c> event.
/// From <c>MatchFound</c> until <c>MatchCompleted</c> or <c>MatchCreationFailed</c> the player cannot join the queue.
/// </summary>
public interface IMatchmakingService
{
    Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken = default);
    Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken = default);
}
