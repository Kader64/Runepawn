using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>Scores every legal action by the situation it leads to and picks one of the best.</summary>
internal sealed class WeightedBotPlayer(BotWeights weights, Random random) : IBotPlayer
{
    public GameAction ChooseAction(GameView view, IReadOnlyList<LegalAction> legalActions)
    {
        if (legalActions.Count == 0)
            throw new ArgumentException("The bot needs at least one legal action.", nameof(legalActions));
        if (legalActions.Count == 1)
            return legalActions[0].Action;

        var before = new Situation(view, weights).Score();
        var scores = legalActions.Select(action => Score(view, action, before)).ToList();
        var best = scores.Max();
        var similar = legalActions.Where((_, index) => scores[index] >= best - weights.SimilarScore).ToList();
        return similar[random.Next(similar.Count)].Action;
    }

    /// <summary>Gain from the action. Rolling and ending the turn are the zero that abilities must beat.</summary>
    private double Score(GameView view, LegalAction legal, double before)
    {
        var after = new Situation(view, weights);
        var cost = 0.0;

        switch (legal.Action)
        {
            case RollDice or EndTurn:
                return 0;
            case RerollDice:
                return weights.Reroll;
            case MovePawn move:
                MoveTo(after, move.Pawn, legal);
                break;
            case CurePawn cure:
                after.Cure(cure.Pawn);
                break;
            case UseAbility ability:
                if (!TryUseAbility(after, view.Phase, ability, legal, out cost)) return double.MinValue;
                break;
            default:
                return double.MinValue;
        }

        foreach (var captured in legal.Captures)
            after.Capture(captured);

        return after.Score() - before + legal.Captures.Count * weights.Capture - cost;
    }

    /// <summary>Returns <c>false</c> when the bot should not use the ability now or does not know it.</summary>
    private bool TryUseAbility(Situation after, TurnPhase phase, UseAbility ability, LegalAction legal, out double cost)
    {
        cost = weights.AbilityUse;
        var type = after.TypeOf(ability.Pawn);

        if (type == PawnTypes.Wizard && ability.Target is { } ally)
        {
            after.Swap(ability.Pawn, ally);
            cost += weights.LostTurn;
            return true;
        }

        if (type == PawnTypes.Poisoner && ability.Target is { } enemy)
        {
            after.Poison(enemy);
            // The move may capture the target, so the shot waits until after the roll.
            return phase != TurnPhase.BeforeRoll;
        }

        if (type == PawnTypes.Trapper)
        {
            after.PlaceTrap(ability.Pawn);
            return true;
        }

        if (type == PawnTypes.Assassin)
        {
            MoveTo(after, ability.Pawn, legal);
            return true;
        }

        if (type == PawnTypes.Chivalry)
        {
            MoveTo(after, ability.Pawn, legal);
            // The stun after a charge that hits nobody costs another turn of the pawn.
            cost += legal.Captures.Count > 0 ? weights.LostTurn : 2 * weights.LostTurn;
            return true;
        }

        return false;
    }

    private static void MoveTo(Situation after, PawnRef pawn, LegalAction legal)
    {
        if (legal.Destination is { } destination)
            after.Move(pawn, destination);
    }
}
