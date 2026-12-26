using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Contracts.Server;

/// <summary>Fact announced between server modules, within one process.</summary>
public interface IServerEvent;

/// <summary>
/// Server event bus, implemented by Host. <see cref="PublishAsync"/> completes only after
/// all handlers have finished. A handler's error is logged and stops neither the other handlers nor the publisher.
/// </summary>
public interface IServerEventBus
{
    Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken = default)
        where TEvent : IServerEvent;
}

/// <summary>Event handler. The module registers it in the DI container and Host calls it.</summary>
public interface IServerEventHandler<in TEvent> where TEvent : IServerEvent
{
    Task HandleAsync(TEvent serverEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Sends a message to a player over SignalR. Implemented by Host, which wraps it in <see cref="ServerEnvelope"/>.
/// The order of messages to one player is preserved. If the player is not connected, the message is dropped.
/// </summary>
public interface IPlayerNotifier
{
    Task SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Published by Identity after creating an account, before returning the token. Loadout then grants the starting content.</summary>
public sealed record PlayerRegistered(PlayerId Player) : IServerEvent;

/// <summary>Published by Host when a player without a hub connection opens one.</summary>
public sealed record PlayerConnected(PlayerId Player) : IServerEvent;

/// <summary>Published by Host when the player's last hub connection closes.</summary>
public sealed record PlayerDisconnected(PlayerId Player) : IServerEvent;

/// <summary>Published by Matchmaking when a match can start. GameSession then creates it.</summary>
/// <param name="Players">Players in seat order: the list index is the seat number.</param>
/// <param name="Bots">Number of bots. They take the seats after the players.</param>
public sealed record MatchFound(MatchId Match, IReadOnlyList<PlayerId> Players, GameMode Mode = GameMode.Duel1v1, int Bots = 0) : IServerEvent;

/// <summary>Published by GameSession when the match could not be created. Matchmaking sends the players <c>SearchFailed</c>.</summary>
public sealed record MatchCreationFailed(MatchId Match, IReadOnlyList<PlayerId> Players, Error Error) : IServerEvent;

/// <summary>
/// Published by GameSession when a player left the match for good, also when they were away at its end. It always comes before
/// <see cref="MatchCompleted"/>. From then on the player can search for another match.
/// </summary>
/// <param name="HasFinished">All pawns of the player were already home.</param>
/// <param name="AgainstPlayers">The match had other players, not only bots from the start.</param>
/// <param name="Mode">Leaving a match with friends brings no penalty.</param>
public sealed record PlayerLeftMatch(
    MatchId Match, PlayerId Player, bool HasFinished, bool AgainstPlayers, DateTimeOffset LeftAt, GameMode Mode = GameMode.Duel1v1) : IServerEvent;

/// <summary>Published by GameSession after saving the result. From then on the players can search for another match.</summary>
/// <param name="Players">Without the bots.</param>
/// <param name="Winner"><c>null</c> when a bot won or the match was aborted.</param>
/// <param name="Places">All seats from the first place to the last, <c>null</c> for a bot. Empty when the match was aborted.</param>
/// <param name="Forfeited">Players who get nothing for the match: they left before bringing their pawns home, or the bot was playing for them at the end, also when it won.</param>
/// <param name="Rounds">Rounds played, as <c>GameView.Round</c>.</param>
/// <param name="Results">Of every player, in the order of <paramref name="Players"/>.</param>
public sealed record MatchCompleted(
    MatchId Match,
    IReadOnlyList<PlayerId> Players,
    PlayerId? Winner,
    MatchEndReason Reason,
    DateTimeOffset EndedAt,
    IReadOnlyList<PlayerId?> Places,
    IReadOnlyList<PlayerId> Forfeited,
    GameMode Mode,
    DateTimeOffset StartedAt,
    int Rounds,
    IReadOnlyList<PlayerResult> Results) : IServerEvent;

/// <summary>What one player played with and did in a match. What a bot did after the player left for good does not count.</summary>
/// <param name="Pawns">In the order of the loadout.</param>
/// <param name="Captured">Enemy pawns captured by the player's pawns, also by their traps, poison and other abilities.</param>
/// <param name="Lost">How many times the player's own pawns were captured, also by their own ability.</param>
/// <param name="Home">Pawns brought home.</param>
public sealed record PlayerResult(
    PlayerId Player, CommanderId Commander, IReadOnlyList<PawnTypeId> Pawns, int Captured, int Lost, int Home);

/// <summary>Published by Economy for each player it has paid for a match. It can come before or after other modules handle <see cref="MatchCompleted"/>.</summary>
/// <param name="Points">Points for the level, 0 when the player has used up today's rewards for matches against bots and with friends.</param>
public sealed record MatchPaid(MatchId Match, PlayerId Player, int Points) : IServerEvent;

/// <summary>A match as GameSession saved it. Older ones have less data than <see cref="MatchCompleted"/>.</summary>
/// <param name="Players">Without the bots.</param>
/// <param name="Winner"><c>null</c> when a bot won.</param>
/// <param name="Places">As in <see cref="MatchCompleted"/>, but empty when only the winner is known.</param>
public sealed record SavedMatch(
    MatchId Match,
    GameMode Mode,
    IReadOnlyList<PlayerId> Players,
    PlayerId? Winner,
    IReadOnlyList<PlayerId?> Places,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt);

/// <summary>Implemented by GameSession, called by Statistics.</summary>
public interface IMatchArchive
{
    /// <summary>All saved matches from the oldest, without the aborted ones. Works only after all modules have started.</summary>
    IAsyncEnumerable<SavedMatch> GetMatchesAsync(CancellationToken cancellationToken = default);
}
