using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Game;

/// <summary>Fact from the match. GameRules returns events in the order in which MatchView should play them.</summary>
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

/// <summary>Start of the match, MatchView shows the draw for turn order.</summary>
public sealed record GameStarted(int StartingSeat) : GameEvent;

public sealed record TurnStarted(int Seat, int TurnNumber) : GameEvent;

public sealed record TurnEnded(int Seat) : GameEvent;

public sealed record DiceRolled(int Seat, int Value, bool IsReroll) : GameEvent;

/// <summary>Extra roll after leaving StartBase.</summary>
public sealed record ExtraRollGranted(int Seat) : GameEvent;

public sealed record PawnLeftBase(PawnRef Pawn, PawnLocation To) : GameEvent;

/// <param name="Steps">All tiles travelled, including the bonus.</param>
/// <param name="BonusSteps">The part that comes from the Scent ability.</param>
public sealed record PawnMoved(PawnRef Pawn, PawnLocation From, PawnLocation To, int Steps, int BonusSteps) : GameEvent;

public sealed record PawnTeleported(PawnRef Pawn, PawnLocation From, PawnLocation To) : GameEvent;

/// <param name="FirstTo">New location of <paramref name="First"/>.</param>
/// <param name="SecondTo">New location of <paramref name="Second"/>.</param>
public sealed record PawnsSwapped(PawnRef First, PawnLocation FirstTo, PawnRef Second, PawnLocation SecondTo) : GameEvent;

[JsonConverter(typeof(JsonStringEnumConverter<CaptureCause>))]
public enum CaptureCause
{
    Move,
    Trap,
    Poison,
}

/// <param name="From">Tile from which the pawn returns to StartBase.</param>
/// <param name="CapturedBy">Pawn that captured, set the trap or poisoned.</param>
public sealed record PawnCaptured(PawnRef Pawn, PawnLocation From, PawnRef CapturedBy, CaptureCause Cause) : GameEvent;

public sealed record PawnReachedHome(PawnRef Pawn) : GameEvent;

/// <summary>Use of an ability. When placing a trap, visible only to its owner.</summary>
public sealed record AbilityUsed(PawnRef Pawn, AbilityId Ability, PawnRef? Target) : GameEvent;

/// <summary>The ability had no effect on the pawn, e.g. because of Fool's Immunity.</summary>
public sealed record AbilityBlocked(PawnRef Pawn, AbilityId Ability, PawnRef Source) : GameEvent;

public sealed record CommanderUsed(int Seat, CommanderId Commander) : GameEvent;

public sealed record EffectApplied(PawnRef Pawn, StatusEffect Effect) : GameEvent;

public sealed record EffectTicked(PawnRef Pawn, StatusEffectId Effect, int TurnsLeft) : GameEvent;

[JsonConverter(typeof(JsonStringEnumConverter<EffectRemovalReason>))]
public enum EffectRemovalReason
{
    /// <summary>The counter reached zero.</summary>
    Expired,
    /// <summary>The player cured the pawn after rolling a 6.</summary>
    Cured,
    EnteredHomeLane,
    Captured,
}

public sealed record EffectRemoved(PawnRef Pawn, StatusEffectId Effect, EffectRemovalReason Reason) : GameEvent;

/// <summary>Visible only to the trap's owner.</summary>
public sealed record TrapPlaced(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>An enemy stepped on the trap. Visible to everyone, followed by <see cref="PawnCaptured"/>.</summary>
public sealed record TrapTriggered(PawnRef Owner, int TrackIndex, PawnRef Victim) : GameEvent;

/// <summary>The trap disappeared without triggering. Visible only to its owner.</summary>
public sealed record TrapRemoved(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>The player brought all pawns to Home.</summary>
public sealed record GameWon(int WinnerSeat) : GameEvent;
