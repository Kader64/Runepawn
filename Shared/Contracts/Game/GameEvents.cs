using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Game;

/// <summary>Fakt z meczu. GameRules zwraca zdarzenia w kolejności, w jakiej MatchView ma je odtworzyć.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(GameStarted), "gameStarted")]
[JsonDerivedType(typeof(TurnStarted), "turnStarted")]
[JsonDerivedType(typeof(TurnEnded), "turnEnded")]
[JsonDerivedType(typeof(DiceRolled), "diceRolled")]
[JsonDerivedType(typeof(ExtraRollGranted), "extraRollGranted")]
[JsonDerivedType(typeof(PawnLeftBase), "pawnLeftBase")]
[JsonDerivedType(typeof(PawnMoved), "pawnMoved")]
[JsonDerivedType(typeof(PawnTeleported), "pawnTeleported")]
[JsonDerivedType(typeof(PawnsSwapped), "pawnsSwapped")]
[JsonDerivedType(typeof(PawnCaptured), "pawnCaptured")]
[JsonDerivedType(typeof(PawnReachedHome), "pawnReachedHome")]
[JsonDerivedType(typeof(AbilityUsed), "abilityUsed")]
[JsonDerivedType(typeof(AbilityBlocked), "abilityBlocked")]
[JsonDerivedType(typeof(CommanderUsed), "commanderUsed")]
[JsonDerivedType(typeof(EffectApplied), "effectApplied")]
[JsonDerivedType(typeof(EffectTicked), "effectTicked")]
[JsonDerivedType(typeof(EffectRemoved), "effectRemoved")]
[JsonDerivedType(typeof(TrapPlaced), "trapPlaced")]
[JsonDerivedType(typeof(TrapTriggered), "trapTriggered")]
[JsonDerivedType(typeof(TrapRemoved), "trapRemoved")]
[JsonDerivedType(typeof(GameWon), "gameWon")]
public abstract record GameEvent;

/// <summary>Początek meczu, MatchView pokazuje losowanie kolejności.</summary>
public sealed record GameStarted(int StartingSeat) : GameEvent;

public sealed record TurnStarted(int Seat, int TurnNumber) : GameEvent;

public sealed record TurnEnded(int Seat) : GameEvent;

public sealed record DiceRolled(int Seat, int Value, bool IsReroll) : GameEvent;

/// <summary>Dodatkowy rzut po wyjściu z bazy startowej.</summary>
public sealed record ExtraRollGranted(int Seat) : GameEvent;

public sealed record PawnLeftBase(PawnRef Pawn, PawnLocation To) : GameEvent;

/// <param name="Steps">Wszystkie przebyte pola, razem z premią.</param>
/// <param name="BonusSteps">Część z umiejętności Scent.</param>
public sealed record PawnMoved(PawnRef Pawn, PawnLocation From, PawnLocation To, int Steps, int BonusSteps) : GameEvent;

public sealed record PawnTeleported(PawnRef Pawn, PawnLocation From, PawnLocation To) : GameEvent;

/// <param name="FirstTo">Nowe miejsce pionka <paramref name="First"/>.</param>
/// <param name="SecondTo">Nowe miejsce pionka <paramref name="Second"/>.</param>
public sealed record PawnsSwapped(PawnRef First, PawnLocation FirstTo, PawnRef Second, PawnLocation SecondTo) : GameEvent;

[JsonConverter(typeof(JsonStringEnumConverter<CaptureCause>))]
public enum CaptureCause
{
    Move,
    Trap,
    Poison,
}

/// <param name="From">Pole, z którego pionek wraca do bazy startowej.</param>
/// <param name="CapturedBy">Pionek, który zbił, zastawił pułapkę albo zatruł.</param>
public sealed record PawnCaptured(PawnRef Pawn, PawnLocation From, PawnRef CapturedBy, CaptureCause Cause) : GameEvent;

public sealed record PawnReachedHome(PawnRef Pawn) : GameEvent;

/// <summary>Użycie umiejętności. Przy stawianiu pułapki widoczne tylko dla jej właściciela.</summary>
public sealed record AbilityUsed(PawnRef Pawn, AbilityId Ability, PawnRef? Target) : GameEvent;

/// <summary>Umiejętność nie zadziałała na pionek, np. przez Fool's Immunity.</summary>
public sealed record AbilityBlocked(PawnRef Pawn, AbilityId Ability, PawnRef Source) : GameEvent;

public sealed record CommanderUsed(int Seat, CommanderId Commander) : GameEvent;

public sealed record EffectApplied(PawnRef Pawn, StatusEffect Effect) : GameEvent;

public sealed record EffectTicked(PawnRef Pawn, StatusEffectId Effect, int TurnsLeft) : GameEvent;

[JsonConverter(typeof(JsonStringEnumConverter<EffectRemovalReason>))]
public enum EffectRemovalReason
{
    /// <summary>Licznik doszedł do zera.</summary>
    Expired,
    /// <summary>Gracz wyleczył pionek po wyrzuceniu 6.</summary>
    Cured,
    EnteredHomeLane,
    Captured,
}

public sealed record EffectRemoved(PawnRef Pawn, StatusEffectId Effect, EffectRemovalReason Reason) : GameEvent;

/// <summary>Widoczne tylko dla właściciela pułapki.</summary>
public sealed record TrapPlaced(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>Wróg wszedł na pułapkę. Widoczne dla wszystkich, po nim następuje <see cref="PawnCaptured"/>.</summary>
public sealed record TrapTriggered(PawnRef Owner, int TrackIndex, PawnRef Victim) : GameEvent;

/// <summary>Pułapka zniknęła bez zadziałania. Widoczne tylko dla właściciela.</summary>
public sealed record TrapRemoved(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>Gracz wprowadził wszystkie pionki do bazy końcowej.</summary>
public sealed record GameWon(int WinnerSeat) : GameEvent;
