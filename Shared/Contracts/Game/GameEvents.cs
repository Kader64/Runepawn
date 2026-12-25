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
[JsonDerivedType(typeof(CaptureBlocked), "captureBlocked")]
[JsonDerivedType(typeof(PawnReborn), "pawnReborn")]
[JsonDerivedType(typeof(WaitingEffectAdded), "waitingEffectAdded")]
[JsonDerivedType(typeof(WaitingEffectUsed), "waitingEffectUsed")]
[JsonDerivedType(typeof(StacksChanged), "stacksChanged")]
[JsonDerivedType(typeof(TrapPlaced), "trapPlaced")]
[JsonDerivedType(typeof(TrapTriggered), "trapTriggered")]
[JsonDerivedType(typeof(TrapRemoved), "trapRemoved")]
[JsonDerivedType(typeof(RunePlaced), "runePlaced")]
[JsonDerivedType(typeof(RuneUsed), "runeUsed")]
[JsonDerivedType(typeof(RuneRemoved), "runeRemoved")]
[JsonDerivedType(typeof(FirePlaced), "firePlaced")]
[JsonDerivedType(typeof(FireRemoved), "fireRemoved")]
[JsonDerivedType(typeof(PlayerFinished), "playerFinished")]
public abstract record GameEvent;

/// <summary>Start of the match, MatchView shows the draw for turn order.</summary>
public sealed record GameStarted(int StartingSeat) : GameEvent;

/// <param name="TurnNumber">Turns of all players so far, with this one.</param>
/// <param name="Round">As <see cref="GameView.Round"/>, so the counter on the screen changes together with the turn.</param>
public sealed record TurnStarted(int Seat, int TurnNumber, int Round) : GameEvent;

public sealed record TurnEnded(int Seat) : GameEvent;

/// <param name="IsSure">The 6 was guaranteed, see <see cref="SeatState.TurnsToSureSix"/>.</param>
public sealed record DiceRolled(int Seat, int Value, bool IsReroll, bool IsSure = false) : GameEvent;

/// <summary>Extra roll, after leaving StartBase or from an ability.</summary>
/// <param name="OnlyFor">The only pawn that may use the roll, <c>null</c> when every pawn may.</param>
public sealed record ExtraRollGranted(int Seat, PawnRef? OnlyFor = null) : GameEvent;

public sealed record PawnLeftBase(PawnRef Pawn, PawnLocation To) : GameEvent;

/// <summary>A pawn walked along the track: by a roll, a charge, pulled by a Siren, sent back by a Chronomancer, moved by a cannon shot, or by a Boatswain's hook.</summary>
/// <param name="Steps">All tiles travelled, including every bonus. Negative when the pawn went back.</param>
/// <param name="BonusSteps">The part that comes from the pawn's own ability, e.g. Scent. The one from a potion has its own <see cref="WaitingEffectUsed"/>.</param>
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
    Charge,
    Fire,
    Starvation,
    /// <summary>Pulled to a Siren.</summary>
    Siren,
    /// <summary>The end of a Berserker's rage.</summary>
    Rage,
    /// <summary>Pulled onto a Boatswain.</summary>
    Hook,
}

/// <param name="From">Tile from which the pawn returns to StartBase.</param>
/// <param name="CapturedBy">Pawn that captured, or whose ability did.</param>
public sealed record PawnCaptured(PawnRef Pawn, PawnLocation From, PawnRef CapturedBy, CaptureCause Cause) : GameEvent;

/// <summary>The pawn's shield saved it from a capture that was not a move onto its tile, e.g. from poison.</summary>
public sealed record CaptureBlocked(PawnRef Pawn, PawnRef Source, CaptureCause Cause) : GameEvent;

/// <summary>A captured pawn went straight from its start base to its start tile. Follows its <see cref="PawnCaptured"/>.</summary>
public sealed record PawnReborn(PawnRef Pawn, PawnLocation To) : GameEvent;

public sealed record PawnReachedHome(PawnRef Pawn) : GameEvent;

/// <summary>Use of an ability, or a passive one that has just worked.</summary>
public sealed record AbilityUsed(PawnRef Pawn, AbilityId Ability, PawnRef? Target) : GameEvent;

/// <summary>The ability had no effect on the pawn, e.g. because of Fool's Immunity.</summary>
public sealed record AbilityBlocked(PawnRef Pawn, AbilityId Ability, PawnRef Source) : GameEvent;

/// <param name="Pawn">The pawn that carries out the order, <c>null</c> when the commander works on the die: a reroll or a guaranteed 6.</param>
/// <param name="Target">As in <see cref="UseCommander"/>.</param>
public sealed record CommanderUsed(int Seat, CommanderId Commander, PawnRef? Pawn = null, PawnRef? Target = null) : GameEvent;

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
    ReachedHome,
}

public sealed record EffectRemoved(PawnRef Pawn, StatusEffectId Effect, EffectRemovalReason Reason) : GameEvent;

/// <summary>The effect waits for the next pawn that the player moves by a roll, see <see cref="SeatState.WaitingEffects"/>.</summary>
/// <param name="Source">Pawn whose ability gave it.</param>
public sealed record WaitingEffectAdded(int Seat, StatusEffectId Effect, PawnRef Source) : GameEvent;

/// <summary>The effect works on this pawn now. Comes before its <see cref="PawnMoved"/>.</summary>
public sealed record WaitingEffectUsed(int Seat, StatusEffectId Effect, PawnRef Pawn) : GameEvent;

/// <summary>The pawn's ability collected something, e.g. a soul. A capture sets the stacks to 0 without this event.</summary>
public sealed record StacksChanged(PawnRef Pawn, int Stacks) : GameEvent;

/// <summary>A new trap, visible to everyone.</summary>
public sealed record TrapPlaced(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>An enemy stepped on the trap. Followed by <see cref="PawnCaptured"/>.</summary>
public sealed record TrapTriggered(PawnRef Owner, int TrackIndex, PawnRef Victim) : GameEvent;

/// <summary>The trap disappeared without triggering.</summary>
public sealed record TrapRemoved(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>A new rune, visible to everyone.</summary>
public sealed record RunePlaced(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>An allied pawn stopped on the rune, which is gone now. Followed by the <see cref="EffectApplied"/> of its shield.</summary>
public sealed record RuneUsed(PawnRef Owner, int TrackIndex, PawnRef Pawn) : GameEvent;

/// <summary>The rune disappeared without being used.</summary>
public sealed record RuneRemoved(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>A pawn left a burning tile behind it. What lay there comes as removed first.</summary>
public sealed record FirePlaced(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>The fire went out or something else was placed there. Capturing a pawn does not put it out.</summary>
public sealed record FireRemoved(PawnRef Owner, int TrackIndex) : GameEvent;

/// <summary>The player brought all pawns to Home and has no more turns.</summary>
/// <param name="Place">1 is the winner. The match goes on until only one player has not finished.</param>
public sealed record PlayerFinished(int Seat, int Place) : GameEvent;
