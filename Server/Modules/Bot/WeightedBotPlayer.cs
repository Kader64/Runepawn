using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.Bot.AbilityUses;

namespace Runepawn.Server.Bot;

/// <summary>Scores every legal action by the situation it leads to and picks one of the best.</summary>
internal sealed class WeightedBotPlayer(BotWeights weights, BotBalance balance, Random random, Playbook? playbook = null) : IBotPlayer
{
    private readonly Playbook _playbook = playbook ?? new Playbook(weights, balance);

    public GameAction ChooseAction(GameView view, IReadOnlyList<LegalAction> legalActions)
    {
        if (legalActions.Count == 0)
            throw new ArgumentException("The bot needs at least one legal action.", nameof(legalActions));
        if (legalActions.Count == 1)
            return legalActions[0].Action;

        var before = new Situation(view, weights, _playbook).Score();
        var scores = legalActions.Select(action => Score(view, action, before)).ToList();
        var best = scores.Max();
        var similar = legalActions.Where((_, index) => scores[index] >= best - weights.SimilarScore).ToList();
        return similar[random.Next(similar.Count)].Action;
    }

    /// <summary>Gain from the action. Rolling and ending the turn are the zero that abilities must beat.</summary>
    private double Score(GameView view, LegalAction legal, double before)
    {
        var after = new Situation(view, weights, _playbook);
        var cost = 0.0;
        IReadOnlyList<PawnRef> captures = legal.Captures;

        switch (legal.Action)
        {
            case RollDice or EndTurn:
                return 0;
            case RerollDice:
                return weights.Reroll;
            case MovePawn move:
                after.Move(move.Pawn, legal.Destination);
                if (legal.Destination?.Zone == PawnZone.Home) captures = [.. captures, .. CapturesOnReachingHome(after, move.Pawn)];
                break;
            case CurePawn cure:
                after.Cure(cure.Pawn);
                break;
            case UseAbility use when after[use.Pawn].Traits.Ability is { } ability:
                if (!TryUse(ability, use)) return double.MinValue;
                break;
            case UseCommander order when _playbook.OrderOf(view.Seats[view.ViewerSeat].Commander) is { } ability:
                if (!TryUse(ability, new UseAbility(order.Pawn, order.Target))) return double.MinValue;
                break;
            // Also an ability or order that the bot does not know.
            default:
                return double.MinValue;
        }

        foreach (var captured in captures)
            after.Capture(captured);

        return after.Score() - before + captures.Count * weights.Capture - cost;

        bool TryUse(AbilityUse ability, UseAbility use)
        {
            cost = (after[use.Pawn].ComesBack ? weights.CooldownUse : weights.AbilityUse) + ability.TurnsLost(after, legal) * weights.LostTurn;
            return ability.IsGoodMoment(view.Phase) && ability.TryPreview(after, use, legal);
        }
    }

    private static IEnumerable<PawnRef> CapturesOnReachingHome(Situation after, PawnRef pawn) =>
        after[pawn].Traits.Threats.SelectMany(threat => threat.CapturesOnReachingHome(after, after[pawn]));
}
