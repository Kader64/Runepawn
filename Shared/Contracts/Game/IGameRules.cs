using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Game;

/// <param name="OnlyVisibleToSeat">Seat that may see the event. <c>null</c> means everyone.</param>
public sealed record EmittedEvent(GameEvent Event, int? OnlyVisibleToSeat = null);

/// <summary>The new state and the events that led to it.</summary>
public sealed record RulesOutcome(GameState State, IReadOnlyList<EmittedEvent> Events);

/// <summary>
/// Rules engine. Implemented by GameRules, called by GameSession. It is deterministic and never modifies the state passed in.
/// </summary>
public interface IGameRules
{
    RulesOutcome CreateGame(MatchSetup setup);

    /// <summary>
    /// Legal actions of the active player. The list is empty only in the <see cref="TurnPhase.Finished"/> phase,
    /// because <see cref="Apply"/> itself ends a turn with no possible action.
    /// </summary>
    IReadOnlyList<LegalAction> GetLegalActions(GameState state);

    /// <summary>Performs the action or returns <see cref="ErrorCode.NotYourTurn"/> or <see cref="ErrorCode.IllegalAction"/>.</summary>
    /// <param name="seat">Seat of the player who sent the action.</param>
    /// <param name="dice">Result 1–6 for <see cref="RollDice"/> and <see cref="RerollDice"/>, <c>null</c> for the others.</param>
    Result<RulesOutcome> Apply(GameState state, int seat, GameAction action, int? dice);

    /// <summary>
    /// State without the information hidden from the player. Removes other players' traps and the uses left of an enemy pawn
    /// with the Place trap ability, because a drop would reveal that a trap was placed.
    /// </summary>
    GameView GetView(GameState state, int viewerSeat);
}

/// <summary>Implemented by Bot, called by GameSession.</summary>
public interface IBotPlayer
{
    /// <summary>Chooses one of the given actions.</summary>
    /// <param name="view">State seen from the seat the bot controls.</param>
    /// <param name="legalActions">Non-empty list.</param>
    GameAction ChooseAction(GameView view, IReadOnlyList<LegalAction> legalActions);
}
