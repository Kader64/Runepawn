using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Game;

/// <summary>Zamiar gracza. O skutkach decyduje GameRules.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RollDice), "rollDice")]
[JsonDerivedType(typeof(RerollDice), "rerollDice")]
[JsonDerivedType(typeof(MovePawn), "movePawn")]
[JsonDerivedType(typeof(CurePawn), "curePawn")]
[JsonDerivedType(typeof(UseAbility), "useAbility")]
[JsonDerivedType(typeof(EndTurn), "endTurn")]
public abstract record GameAction;

public sealed record RollDice : GameAction;

/// <summary>Umiejętność dowódcy Oracle: powtórzenie rzutu przed wyborem ruchu.</summary>
public sealed record RerollDice : GameAction;

/// <summary>Ruch o wynik rzutu. Dla pionka w bazie startowej oznacza wyjście po wyrzuceniu 6.</summary>
public sealed record MovePawn(PawnRef Pawn) : GameAction;

/// <summary>Po wyrzuceniu 6: wyleczenie zatrutego pionka zamiast ruchu. Kończy turę.</summary>
public sealed record CurePawn(PawnRef Pawn) : GameAction;

/// <param name="Target">Pionek docelowy albo <c>null</c>, gdy umiejętność go nie wymaga (np. pułapka).</param>
public sealed record UseAbility(PawnRef Pawn, PawnRef? Target) : GameAction;

/// <summary>Dozwolone po ruchu oraz po rzucie, gdy żaden ruch nie jest możliwy, a gracz mógłby jeszcze powtórzyć rzut.</summary>
public sealed record EndTurn : GameAction;

/// <summary>
/// Dozwolona akcja z podglądem skutku, żeby klient i bot nie liczyły zasad. Podgląd nie może zdradzać ukrytej pułapki.
/// </summary>
/// <param name="Destination">Gdzie stanie pionek wykonujący akcję, <c>null</c> gdy się nie rusza.</param>
/// <param name="Captures">Wrogie pionki, które zostaną od razu zbite.</param>
public sealed record LegalAction(GameAction Action, PawnLocation? Destination, IReadOnlyList<PawnRef> Captures);
