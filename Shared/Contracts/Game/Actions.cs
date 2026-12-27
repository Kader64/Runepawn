using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Game;

/// <summary>The player's intent. GameRules decides the outcome.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RollDice), "rollDice")]
[JsonDerivedType(typeof(RerollDice), "rerollDice")]
[JsonDerivedType(typeof(MovePawn), "movePawn")]
[JsonDerivedType(typeof(CurePawn), "curePawn")]
[JsonDerivedType(typeof(UseAbility), "useAbility")]
[JsonDerivedType(typeof(UseCommander), "useCommander")]
[JsonDerivedType(typeof(EndTurn), "endTurn")]
public abstract record GameAction;

public sealed record RollDice : GameAction;

/// <summary>Oracle commander ability: reroll before choosing a move.</summary>
public sealed record RerollDice : GameAction;

/// <summary>Move by the dice result. For a pawn in StartBase it means leaving the base after rolling a 6.</summary>
public sealed record MovePawn(PawnRef Pawn) : GameAction;

/// <summary>After rolling a 6: cure a poisoned pawn instead of moving. Ends the turn.</summary>
public sealed record CurePawn(PawnRef Pawn) : GameAction;

/// <param name="Target">Target pawn, or <c>null</c> when the ability needs none (e.g. a trap).</param>
public sealed record UseAbility(PawnRef Pawn, PawnRef? Target) : GameAction;

/// <summary>The commander gives an order to a pawn, which then acts as if the ability were its own.</summary>
/// <param name="Pawn">The player's pawn that carries out the order.</param>
/// <param name="Target">As in <see cref="UseAbility"/>.</param>
public sealed record UseCommander(PawnRef Pawn, PawnRef? Target) : GameAction;

/// <summary>Legal after the move, and after a roll when no move is possible but the player could still reroll.</summary>
public sealed record EndTurn : GameAction;

/// <summary>
/// Legal action with a preview of its outcome, so the client and the bot do not compute rules.
/// </summary>
/// <param name="Destination">Where the acting pawn will stand, <c>null</c> when it does not move. A trap there captures it.</param>
/// <param name="Captures">Enemy pawns that will be captured immediately. Empty when a trap on the destination works first.</param>
public sealed record LegalAction(GameAction Action, PawnLocation? Destination, IReadOnlyList<PawnRef> Captures);
