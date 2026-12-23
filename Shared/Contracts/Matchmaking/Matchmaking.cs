using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;

namespace Runepawn.Contracts.Matchmaking;

[JsonConverter(typeof(JsonStringEnumConverter<GameMode>))]
public enum GameMode
{
    Duel1v1,
    /// <summary>Four players, every one alone. Shown to the player as 1v1v1v1.</summary>
    FourPlayers,
    /// <summary>One player against 1 to 3 bots. The match is found at once.</summary>
    BotMatch,
}

/// <param name="Bots">Number of opponents in <see cref="GameMode.BotMatch"/>, from 1 to <see cref="MaxBots"/>. 0 in the other modes.</param>
public sealed record JoinQueueRequest(GameMode Mode, int Bots = 0) : Message
{
    public const int MaxBots = 3;
}

public sealed record LeaveQueueRequest : Message;

/// <summary>Sent by Matchmaking after joining the queue. The client counts the search time from receiving it.</summary>
public sealed record SearchStarted(GameMode Mode) : ServerMessage;

/// <summary>
/// Sent by Matchmaking to everyone who waits for the same match of more than two players, whenever someone joins or leaves.
/// </summary>
/// <param name="Players">Those who wait, the longest first. The receiver is one of them.</param>
/// <param name="PlayersNeeded">How many players the match needs.</param>
public sealed record SearchProgress(IReadOnlyList<PlayerSummary> Players, int PlayersNeeded) : ServerMessage;

/// <summary>Sent by Matchmaking after the player cancels.</summary>
public sealed record SearchCancelled : ServerMessage;

/// <summary>Sent by Matchmaking when an error stopped the search.</summary>
public sealed record SearchFailed(Error Error) : ServerMessage;

/// <summary>The player's penalty for leaving matches against other players.</summary>
/// <param name="BlockedForMs">Time until the player can search again, at the moment of sending. 0 when they can already.</param>
/// <param name="NextBlockMs">How long the search would be blocked if the player left a match now.</param>
public sealed record LeavePenaltyResponse(int BlockedForMs, int NextBlockMs) : Message;

/// <summary>
/// Implemented by Matchmaking, called by Host. A disconnection arrives as the <c>PlayerDisconnected</c> event.
/// From <c>MatchFound</c> until <c>MatchCompleted</c> or <c>MatchCreationFailed</c> the player cannot join the queue,
/// unless <c>PlayerLeftMatch</c> comes earlier.
/// </summary>
public interface IMatchmakingService
{
    Task<Result> JoinQueueAsync(PlayerId player, JoinQueueRequest request, CancellationToken cancellationToken = default);
    Task<Result> LeaveQueueAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<LeavePenaltyResponse> GetLeavePenaltyAsync(PlayerId player, CancellationToken cancellationToken = default);
}
