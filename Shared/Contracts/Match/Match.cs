using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Match;

// Client → server

/// <summary>Enters the match or returns after a disconnection. Gives control back to the player if the bot took over.</summary>
public sealed record JoinMatchRequest(MatchId Match) : Message;

/// <param name="ActionNumber">
/// Number from the <see cref="ActionPrompt"/> the player is answering. Repeating an accepted number returns success
/// without running it again, and the number of a decision made by the server gives <see cref="ErrorCode.StaleAction"/>.
/// </param>
public sealed record SubmitActionRequest(MatchId Match, long ActionNumber, GameAction Action) : Message;

/// <summary>The return button on the inactivity warning. Also works after the bot has taken over.</summary>
public sealed record ConfirmPresenceRequest(MatchId Match) : Message;

/// <summary>
/// Leaves the match for good: the player gets no more messages about it, cannot return and can search again, unless
/// <c>SearchBlocked</c> stops them. A player with all pawns home keeps their result.
/// When everybody else has left, it ends the match instead: the player wins and gets <see cref="MatchEnded"/>.
/// </summary>
public sealed record LeaveMatchRequest(MatchId Match) : Message;

/// <param name="Match">The player's ongoing match or <c>null</c>.</param>
public sealed record ActiveMatchResponse(MatchId? Match) : Message;

// Server → client

[JsonConverter(typeof(JsonStringEnumConverter<SeatController>))]
public enum SeatController
{
    Player,
    Bot,
}

/// <param name="Player">For a bot only the name matters.</param>
/// <param name="Controller">Who decides now. A bot can also stand in for a player who is away.</param>
/// <param name="IsBot">The seat has belonged to a bot from the start.</param>
/// <param name="ReturnTimeLeftMs">As in <see cref="SeatControlChanged"/>.</param>
public sealed record MatchSeat(
    int Seat, PlayerSummary Player, SeatController Controller, bool IsBot = false, int? ReturnTimeLeftMs = null);

/// <summary>Request for a decision. Only the active player gets it.</summary>
/// <param name="ActionNumber">Consecutive decision number, counted separately for each player from 1.</param>
public sealed record ActionPrompt(long ActionNumber, IReadOnlyList<LegalAction> LegalActions);

/// <summary>Sent by GameSession after creating the match. The client responds by calling <c>JoinMatch</c>.</summary>
public sealed record MatchReady(MatchId Match) : ServerMessage;

/// <summary>Full state after every <c>JoinMatch</c>. Replaces everything the client knew before.</summary>
/// <param name="LastEventNumber">Number of the last event included in <paramref name="View"/>.</param>
/// <param name="TurnTimeLeftMs">Time left in the turn at the moment of sending. Does not depend on the phone's clock.</param>
/// <param name="Prompt"><c>null</c> when it is the opponent's turn.</param>
/// <param name="Mode">Leaving a match with friends brings no penalty.</param>
public sealed record MatchSnapshot(
    MatchId Match,
    IReadOnlyList<MatchSeat> Seats,
    GameView View,
    long LastEventNumber,
    int TurnTimeLeftMs,
    ActionPrompt? Prompt,
    GameMode Mode = GameMode.Duel1v1) : ServerMessage;

/// <summary>Events caused by one action and the state after them. When the player can see none of them, the message is not sent.</summary>
/// <param name="FirstEventNumber">
/// Number of the first event, the rest are consecutive. Numbering is separate for each player, so that a gap does not reveal
/// a hidden event. When the client detects a gap, it calls <c>JoinMatch</c> again.
/// </param>
public sealed record MatchUpdate(
    MatchId Match,
    long FirstEventNumber,
    IReadOnlyList<GameEvent> Events,
    GameView View,
    int TurnTimeLeftMs,
    ActionPrompt? Prompt) : ServerMessage;

/// <summary>Warning after a turn without any action by the player.</summary>
/// <param name="TimeLeftMs">Time until the bot takes over, at the moment of sending.</param>
public sealed record InactivityWarning(MatchId Match, int TimeLeftMs) : ServerMessage;

/// <summary>The bot took over, the player regained control, or a player who was away is out of the match. Sent to all players in it.</summary>
/// <param name="ReturnTimeLeftMs">
/// How long the player may still return, at the moment of sending. <c>null</c> when they play themselves, and when nobody
/// can return to the seat.
/// </param>
public sealed record SeatControlChanged(
    MatchId Match, int Seat, SeatController Controller, int? ReturnTimeLeftMs = null) : ServerMessage;

[JsonConverter(typeof(JsonStringEnumConverter<MatchEndReason>))]
public enum MatchEndReason
{
    /// <summary>All players but one have brought their pawns home.</summary>
    AllPawnsHome,
    /// <summary>So many players left that nothing remained to be decided.</summary>
    PlayersLeft,
    /// <summary>The last round has been played, see <c>GameView.LastRound</c>. Those who had not finished are placed by their pawns.</summary>
    RoundLimit,
    /// <summary>Server error, no winner.</summary>
    Aborted,
}

/// <param name="Places">All seats, from the first place to the last. Empty when the match was aborted.</param>
public sealed record MatchEnded(MatchId Match, IReadOnlyList<int> Places, MatchEndReason Reason) : ServerMessage
{
    /// <summary><c>null</c> when the match was aborted.</summary>
    [JsonIgnore]
    public int? WinnerSeat => Places.Count > 0 ? Places[0] : null;
}

/// <summary>Implemented by GameSession, called by Host. Match creation starts with the <c>MatchFound</c> event.</summary>
public interface IGameSessionService
{
    /// <summary>On success the player receives <see cref="MatchSnapshot"/>.</summary>
    Task<Result> JoinMatchAsync(PlayerId player, JoinMatchRequest request, CancellationToken cancellationToken = default);
    Task<Result> SubmitActionAsync(PlayerId player, SubmitActionRequest request, CancellationToken cancellationToken = default);
    Task<Result> ConfirmPresenceAsync(PlayerId player, ConfirmPresenceRequest request, CancellationToken cancellationToken = default);
    /// <summary>Succeeds again when repeated, or gives <see cref="ErrorCode.MatchAlreadyEnded"/> when the match is over.</summary>
    Task<Result> LeaveMatchAsync(PlayerId player, LeaveMatchRequest request, CancellationToken cancellationToken = default);
    Task<ActiveMatchResponse> GetActiveMatchAsync(PlayerId player, CancellationToken cancellationToken = default);
}
