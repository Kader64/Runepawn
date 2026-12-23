using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Game;

/// <param name="OnlyVisibleToSeat">Miejsce, które może zobaczyć zdarzenie. <c>null</c> oznacza wszystkich.</param>
public sealed record EmittedEvent(GameEvent Event, int? OnlyVisibleToSeat = null);

/// <summary>Nowy stan i zdarzenia, które do niego doprowadziły.</summary>
public sealed record RulesOutcome(GameState State, IReadOnlyList<EmittedEvent> Events);

/// <summary>
/// Silnik zasad. Implementuje GameRules, woła GameSession. Jest deterministyczny i nie zmienia przekazanego stanu.
/// </summary>
public interface IGameRules
{
    RulesOutcome CreateGame(MatchSetup setup);

    /// <summary>
    /// Dozwolone akcje aktywnego gracza. Lista jest pusta tylko w fazie <see cref="TurnPhase.Finished"/>,
    /// bo turę bez możliwej akcji kończy sam <see cref="Apply"/>.
    /// </summary>
    IReadOnlyList<LegalAction> GetLegalActions(GameState state);

    /// <summary>Wykonuje akcję albo zwraca <see cref="ErrorCode.NotYourTurn"/> lub <see cref="ErrorCode.IllegalAction"/>.</summary>
    /// <param name="seat">Miejsce gracza, który wysłał akcję.</param>
    /// <param name="dice">Wynik 1–6 dla <see cref="RollDice"/> i <see cref="RerollDice"/>, dla pozostałych <c>null</c>.</param>
    Result<RulesOutcome> Apply(GameState state, int seat, GameAction action, int? dice);

    /// <summary>
    /// Stan bez informacji ukrytych przed graczem. Usuwa cudze pułapki oraz liczbę użyć pionka przeciwnika
    /// z umiejętnością Place trap, bo jej spadek zdradzałby postawienie pułapki.
    /// </summary>
    GameView GetView(GameState state, int viewerSeat);
}

/// <summary>Implementuje Bot, woła GameSession.</summary>
public interface IBotPlayer
{
    /// <summary>Wybiera jedną z podanych akcji.</summary>
    /// <param name="view">Stan widziany z miejsca, którym bot steruje.</param>
    /// <param name="legalActions">Niepusta lista.</param>
    GameAction ChooseAction(GameView view, IReadOnlyList<LegalAction> legalActions);
}
