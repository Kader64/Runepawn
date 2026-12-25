using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot.Risks;

/// <summary>A danger that a pawn brings to its enemies by its ability. Immune pawns are never asked about.</summary>
internal abstract class Threat
{
    /// <inheritdoc cref="Risk.For"/>
    public abstract double For(Situation situation, BotPawn source, BotPawn victim);

    /// <summary>Pawns captured when the source enters home. The preview of a move does not list them.</summary>
    public virtual IReadOnlyList<PawnRef> CapturesOnReachingHome(Situation situation, BotPawn source) => [];
}

/// <summary>Captures those that stay too long near the source. The longer there is to leave, the smaller the risk.</summary>
internal sealed class FireAround(BotBalance balance) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        if (!source.IsOnBoard || !situation.CanActNextTurn(source) || BotPawn.TilesBetween(source, victim) > balance.FireRadius + source.Stacks) return 0;

        // The turn that the bot is finishing already counts, an enemy still has its next move.
        var movesLeft = victim.TurnsOf(StatusEffects.Burning) is { } turns
            ? turns - (situation.IsOwn(victim) ? 1 : 0)
            : balance.BurningTurns;
        return 1.0 / ((movesLeft + 1) * (movesLeft + 1));
    }
}

/// <summary>
/// Pulls pawns towards the source at the start of its owner's turn. The bot's pawns are pulled right after its turn, so the nearest
/// one is lost. An enemy still has a turn to get away.
/// </summary>
internal sealed class PullTowards(BotWeights weights, BotBalance balance) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        // From her home lane a Siren only pulls and captures nobody.
        if (!source.IsOnTrack || !situation.CanActNextTurn(source)) return 0;

        // A preview may put both on one tile.
        var distance = Math.Max(1, BotPawn.TilesBetween(source, victim));
        return distance <= balance.PullRange ? weights.Attack(situation.IsOwn(victim)) / (distance * distance) : 0;
    }
}

/// <summary>Runs to the nearest pawn or the next corner, and captures an enemy.</summary>
internal sealed class ChargeAhead(BotWeights weights) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        if (!source.IsOnTrack || !source.AbilityReady || !situation.CanActNextTurn(source) || !IsNearestAhead(situation, source, victim)) return 0;
        return weights.Attack(situation.IsOwn(victim)) * weights.ChargeChance;
    }

    private static bool IsNearestAhead(Situation situation, BotPawn source, BotPawn victim)
    {
        for (var steps = source.Steps!.Value + 1; steps < Board.TrackTilesPerPawn; steps++)
        {
            var tile = source.TileAt(steps);
            if (situation.PawnOn(tile) is { } nearest) return nearest.Ref == victim.Ref && !situation.IsTrapped(source, tile);
            if (Board.TrackCorners.Contains(tile)) return false;
        }
        return false;
    }
}

/// <summary>Captures the most advanced enemies on the track when the source enters home.</summary>
internal sealed class CaptureOnReachingHome(BotWeights weights, BotBalance balance) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        if (source.Steps is not { } steps || Board.HomeSteps - steps is var left && (left < 1 || left > Situation.DiceSides * situation.TilesPerDot)
            || !situation.CanActNextTurn(source)) return 0;
        // Home needs no exact roll, so a higher one is good too.
        var rolls = Situation.DiceSides - (left - 1) / situation.TilesPerDot;
        return CapturesOnReachingHome(situation, source).Contains(victim.Ref)
            ? weights.Attack(situation.IsOwn(victim)) * rolls / Situation.DiceSides
            : 0;
    }

    public override IReadOnlyList<PawnRef> CapturesOnReachingHome(Situation situation, BotPawn source)
    {
        var enemies = situation.EnemiesOf(source).Where(enemy => enemy.IsOnTrack && !enemy.Traits.IsImmune)
            .OrderByDescending(enemy => enemy.Steps).ToList();
        return [.. enemies.Take(balance.StarvationCaptures(enemies.Count)).Select(enemy => enemy.Ref)];
    }
}
