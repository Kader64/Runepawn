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

/// <summary>Published by Host when the player's last hub connection closes.</summary>
public sealed record PlayerDisconnected(PlayerId Player) : IServerEvent;

/// <summary>Published by Matchmaking when a match has all its players. GameSession then creates the match.</summary>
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
public sealed record PlayerLeftMatch(
    MatchId Match, PlayerId Player, bool HasFinished, bool AgainstPlayers, DateTimeOffset LeftAt) : IServerEvent;

/// <summary>Published by GameSession after saving the result. From then on the players can search for another match.</summary>
/// <param name="Players">Without the bots.</param>
/// <param name="Winner"><c>null</c> when a bot won or the match was aborted.</param>
/// <param name="Places">All seats from the first place to the last, <c>null</c> for a bot. Empty when the match was aborted.</param>
/// <param name="Forfeited">Players who get nothing for the match: they left before bringing their pawns home, or the bot was playing for them at the end, also when it won.</param>
public sealed record MatchCompleted(
    MatchId Match,
    IReadOnlyList<PlayerId> Players,
    PlayerId? Winner,
    MatchEndReason Reason,
    DateTimeOffset EndedAt,
    IReadOnlyList<PlayerId?> Places,
    IReadOnlyList<PlayerId> Forfeited) : IServerEvent;
