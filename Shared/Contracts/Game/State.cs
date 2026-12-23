using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Contracts.Game;

/// <summary>Wymiary planszy, wspólne dla GameRules, Bot i MatchView.</summary>
public static class Board
{
    public const int TrackLength = 52;
    /// <summary>Pola trasy na drodze jednego pionka, razem z polem startowym.</summary>
    public const int TrackTilesPerPawn = 51;
    public const int HomeLaneLength = 5;
    /// <summary>Wartość <see cref="PawnState.Steps"/> w bazie końcowej.</summary>
    public const int HomeSteps = TrackTilesPerPawn + HomeLaneLength;
    public const int PawnsPerPlayer = 4;

    /// <summary>Pola startowe w 1v1. Indeks na liście to numer miejsca.</summary>
    public static readonly IReadOnlyList<int> DuelStartTiles = [0, 26];
}

[JsonConverter(typeof(JsonStringEnumConverter<PawnZone>))]
public enum PawnZone
{
    StartBase,
    Track,
    HomeLane,
    Home,
}

/// <param name="Index">Na trasie 0–51, na ścieżce końcowej 0–4, w bazach zawsze 0.</param>
public readonly record struct PawnLocation(PawnZone Zone, int Index);

/// <summary>Konkretny pionek w meczu.</summary>
/// <param name="Seat">Numer miejsca właściciela, od 0.</param>
/// <param name="Slot">Pozycja w zestawie, 0–3.</param>
public readonly record struct PawnRef(int Seat, int Slot);

/// <param name="TurnsLeft">Tury właściciela pionka, na którym działa efekt. Maleje na końcu jego tury.</param>
/// <param name="Source">Pionek, który nałożył efekt.</param>
public sealed record StatusEffect(StatusEffectId Id, int TurnsLeft, PawnRef Source);

/// <param name="Steps">Pola przebyte od startowego: 0 to pole startowe, <see cref="Board.HomeSteps"/> to meta, <c>null</c> to baza startowa.</param>
/// <param name="AbilityUsesLeft"><c>null</c> oznacza brak limitu, a w <see cref="GameView"/> także wartość ukrytą przed oglądającym.</param>
/// <param name="LeftBaseThisTurn">Pionek wyszedł w tej turze, więc nie może użyć umiejętności.</param>
public sealed record PawnState(
    PawnRef Pawn,
    PawnTypeId Type,
    PawnLocation Location,
    int? Steps,
    int? AbilityUsesLeft,
    bool LeftBaseThisTurn,
    IReadOnlyList<StatusEffect> Effects);

/// <param name="CommanderUsesLeft"><c>null</c> oznacza brak limitu.</param>
public sealed record SeatState(int Seat, CommanderId Commander, int? CommanderUsesLeft, IReadOnlyList<PawnState> Pawns);

public sealed record TrapState(PawnRef Owner, int TrackIndex);

[JsonConverter(typeof(JsonStringEnumConverter<TurnPhase>))]
public enum TurnPhase
{
    /// <summary>Przed rzutem, także przed dodatkowym.</summary>
    BeforeRoll,
    /// <summary>Po rzucie: wybór pionka, wyleczenie albo powtórzenie rzutu.</summary>
    ChooseMove,
    /// <summary>Po ruchu: umiejętności ACTIVE albo koniec tury.</summary>
    AfterMove,
    /// <summary>Mecz skończony, brak dozwolonych akcji.</summary>
    Finished,
}

/// <summary>
/// Pełny stan meczu razem z ukrytymi pułapkami. Zna go tylko serwer.
/// Do gracza i bota trafia wyłącznie <see cref="GameView"/>.
/// </summary>
/// <param name="RollIsFinal">Wynik pochodzi z powtórzonego rzutu, więc nie można go powtórzyć ponownie.</param>
public sealed record GameState(
    int ActiveSeat,
    int TurnNumber,
    TurnPhase Phase,
    int? Roll,
    bool RollIsFinal,
    IReadOnlyList<SeatState> Seats,
    IReadOnlyList<TrapState> Traps,
    int? WinnerSeat);

/// <summary>Stan widziany przez jednego gracza.</summary>
/// <param name="Roll">Wynik kostki w fazie <see cref="TurnPhase.ChooseMove"/>, poza nią <c>null</c>.</param>
/// <param name="OwnTraps">Tylko pułapki oglądającego.</param>
public sealed record GameView(
    int ViewerSeat,
    int ActiveSeat,
    int TurnNumber,
    TurnPhase Phase,
    int? Roll,
    IReadOnlyList<SeatState> Seats,
    IReadOnlyList<TrapState> OwnTraps,
    int? WinnerSeat);

/// <summary>Dane do utworzenia meczu.</summary>
/// <param name="Seats">Indeks na liście to numer miejsca.</param>
/// <param name="StartingSeat">Wylosowany przez GameSession.</param>
public sealed record MatchSetup(IReadOnlyList<MatchLoadout> Seats, int StartingSeat);
