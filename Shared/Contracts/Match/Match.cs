using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;

namespace Runepawn.Contracts.Match;

// Klient → serwer

/// <summary>Wejście do meczu albo powrót po rozłączeniu. Oddaje graczowi sterowanie, jeśli przejął je bot.</summary>
public sealed record JoinMatchRequest(MatchId Match) : Message;

/// <param name="ActionNumber">
/// Numer z <see cref="ActionPrompt"/>, na który odpowiada gracz. Powtórzenie przyjętego numeru zwraca sukces
/// bez ponownego wykonania, a numer decyzji rozstrzygniętej przez serwer daje <see cref="ErrorCode.StaleAction"/>.
/// </param>
public sealed record SubmitActionRequest(MatchId Match, long ActionNumber, GameAction Action) : Message;

/// <summary>Przycisk powrotu na ostrzeżeniu o nieaktywności. Działa też po przejęciu przez bota.</summary>
public sealed record ConfirmPresenceRequest(MatchId Match) : Message;

/// <param name="Match">Trwający mecz gracza albo <c>null</c>.</param>
public sealed record ActiveMatchResponse(MatchId? Match) : Message;

// Serwer → klient

[JsonConverter(typeof(JsonStringEnumConverter<SeatController>))]
public enum SeatController
{
    Player,
    Bot,
}

public sealed record MatchSeat(int Seat, PlayerSummary Player, SeatController Controller);

/// <summary>Prośba o decyzję. Dostaje ją tylko aktywny gracz.</summary>
/// <param name="ActionNumber">Kolejny numer decyzji, liczony osobno dla każdego gracza od 1.</param>
public sealed record ActionPrompt(long ActionNumber, IReadOnlyList<LegalAction> LegalActions);

/// <summary>Wysyła GameSession po utworzeniu meczu. Klient odpowiada metodą <c>JoinMatch</c>.</summary>
public sealed record MatchReady(MatchId Match) : ServerMessage;

/// <summary>Pełny stan po każdym <c>JoinMatch</c>. Zastępuje wszystko, co klient wiedział wcześniej.</summary>
/// <param name="LastEventNumber">Numer ostatniego zdarzenia ujętego w <paramref name="View"/>.</param>
/// <param name="TurnTimeLeftMs">Czas do końca tury w chwili wysłania. Nie zależy od zegara telefonu.</param>
/// <param name="Prompt"><c>null</c>, gdy ruch ma przeciwnik.</param>
public sealed record MatchSnapshot(
    MatchId Match,
    IReadOnlyList<MatchSeat> Seats,
    GameView View,
    long LastEventNumber,
    int TurnTimeLeftMs,
    ActionPrompt? Prompt) : ServerMessage;

/// <summary>Zdarzenia po jednej akcji i stan po nich. Gdy gracz nie widzi żadnego z nich, wiadomości nie wysyłamy.</summary>
/// <param name="FirstEventNumber">
/// Numer pierwszego zdarzenia, następne są kolejne. Numeracja jest osobna dla każdego gracza, żeby luka nie zdradzała
/// ukrytego zdarzenia. Gdy klient wykryje lukę, woła ponownie <c>JoinMatch</c>.
/// </param>
public sealed record MatchUpdate(
    MatchId Match,
    long FirstEventNumber,
    IReadOnlyList<GameEvent> Events,
    GameView View,
    int TurnTimeLeftMs,
    ActionPrompt? Prompt) : ServerMessage;

/// <summary>Ostrzeżenie po turze bez żadnej akcji gracza.</summary>
/// <param name="TimeLeftMs">Czas do przejęcia sterowania przez bota w chwili wysłania.</param>
public sealed record InactivityWarning(MatchId Match, int TimeLeftMs) : ServerMessage;

/// <summary>Bot przejął sterowanie albo gracz je odzyskał. Dostają to wszyscy gracze.</summary>
public sealed record SeatControlChanged(MatchId Match, int Seat, SeatController Controller) : ServerMessage;

[JsonConverter(typeof(JsonStringEnumConverter<MatchEndReason>))]
public enum MatchEndReason
{
    AllPawnsHome,
    /// <summary>Błąd serwera, mecz bez zwycięzcy.</summary>
    Aborted,
}

/// <param name="WinnerSeat"><c>null</c>, gdy mecz został przerwany.</param>
public sealed record MatchEnded(MatchId Match, int? WinnerSeat, MatchEndReason Reason) : ServerMessage;

/// <summary>Implementuje GameSession, woła Host. Utworzenie meczu zaczyna zdarzenie <c>MatchFound</c>.</summary>
public interface IGameSessionService
{
    /// <summary>Po sukcesie gracz dostaje <see cref="MatchSnapshot"/>.</summary>
    Task<Result> JoinMatchAsync(PlayerId player, JoinMatchRequest request, CancellationToken cancellationToken = default);
    Task<Result> SubmitActionAsync(PlayerId player, SubmitActionRequest request, CancellationToken cancellationToken = default);
    Task<Result> ConfirmPresenceAsync(PlayerId player, ConfirmPresenceRequest request, CancellationToken cancellationToken = default);
    Task<ActiveMatchResponse> GetActiveMatchAsync(PlayerId player, CancellationToken cancellationToken = default);
}
