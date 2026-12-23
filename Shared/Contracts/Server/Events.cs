using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;

namespace Runepawn.Contracts.Server;

/// <summary>Fakt ogłaszany między modułami serwera, wewnątrz jednego procesu.</summary>
public interface IServerEvent;

/// <summary>
/// Szyna zdarzeń serwera, implementowana przez Host. <see cref="PublishAsync"/> kończy się dopiero po
/// zakończeniu wszystkich odbiorców. Błąd odbiorcy jest logowany i nie przerywa pozostałych ani nadawcy.
/// </summary>
public interface IServerEventBus
{
    Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken = default)
        where TEvent : IServerEvent;
}

/// <summary>Odbiorca zdarzenia. Moduł rejestruje go w kontenerze DI, a Host go wywołuje.</summary>
public interface IServerEventHandler<in TEvent> where TEvent : IServerEvent
{
    Task HandleAsync(TEvent serverEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Wysyła wiadomość do gracza przez SignalR. Implementuje Host, który pakuje ją w <see cref="ServerEnvelope"/>.
/// Kolejność wiadomości do jednego gracza jest zachowana. Gdy gracz nie ma połączenia, wiadomość przepada.
/// </summary>
public interface IPlayerNotifier
{
    Task SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Publikuje Identity po utworzeniu konta, przed zwróceniem tokenu. Loadout nadaje wtedy zawartość startową.</summary>
public sealed record PlayerRegistered(PlayerId Player) : IServerEvent;

/// <summary>Publikuje Host, gdy zamknie się ostatnie połączenie gracza z hubem.</summary>
public sealed record PlayerDisconnected(PlayerId Player) : IServerEvent;

/// <summary>Publikuje Matchmaking po dobraniu graczy. GameSession tworzy wtedy mecz.</summary>
/// <param name="Players">Gracze w kolejności miejsc: indeks na liście to numer miejsca.</param>
public sealed record MatchFound(MatchId Match, IReadOnlyList<PlayerId> Players) : IServerEvent;

/// <summary>Publikuje GameSession, gdy nie udało się utworzyć meczu. Matchmaking wysyła graczom <c>SearchFailed</c>.</summary>
public sealed record MatchCreationFailed(MatchId Match, IReadOnlyList<PlayerId> Players, Error Error) : IServerEvent;

/// <summary>Publikuje GameSession po zapisaniu wyniku. Od tej chwili gracze mogą szukać kolejnego meczu.</summary>
/// <param name="Winner"><c>null</c>, gdy mecz został przerwany.</param>
public sealed record MatchCompleted(
    MatchId Match,
    IReadOnlyList<PlayerId> Players,
    PlayerId? Winner,
    MatchEndReason Reason,
    DateTimeOffset EndedAt) : IServerEvent;
