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
        if (!source.IsOnTrack || BotPawn.TilesBetween(source, victim) > balance.FireRadius + source.Stacks) return 0;

        // The turn that the bot is finishing already counts, an enemy still has its next move.
        var movesLeft = victim.TurnsOf(StatusEffects.Burning) is { } turns
            ? turns - (situation.IsOwn(victim) ? 1 : 0)
            : balance.BurningTurns;
        return 1.0 / ((movesLeft + 1) * (movesLeft + 1));
    }
}

/// <summary>Pulls pawns towards the source every turn. Needs no roll, so the nearest pawn is lost unless something changes.</summary>
internal sealed class PullTowards(BotBalance balance) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        if (!source.IsOnTrack || Board.DuelStartTiles.Contains(victim.Tile)) return 0;

        // A preview may put both on one tile.
        var distance = Math.Max(1, BotPawn.TilesBetween(source, victim));
        return distance <= balance.PullRange ? 1.0 / (distance * distance) : 0;
    }
}

/// <summary>Runs to the next corner and captures the first enemy on the way.</summary>
internal sealed class ChargeAhead(BotWeights weights) : Threat
{
    public override double For(Situation situation, BotPawn source, BotPawn victim)
    {
        if (!source.IsOnTrack || !source.AbilityReady || !situation.CanActNextTurn(source) || !IsFirstOnTheWay(situation, source, victim)) return 0;
        return weights.Attack(situation.IsOwn(victim)) * weights.ChargeChance;
    }

    private static bool IsFirstOnTheWay(Situation situation, BotPawn source, BotPawn victim)
    {
        for (var steps = source.Steps!.Value + 1; steps < Board.TrackTilesPerPawn; steps++)
        {
            var tile = BotPawn.TileAt(source.Ref.Seat, steps);
            if (!Board.DuelStartTiles.Contains(tile)
                && situation.EnemiesOf(source).FirstOrDefault(enemy => enemy.IsOnTrack && enemy.Tile == tile && !enemy.Traits.IsImmune) is { } first)
                return first.Ref == victim.Ref;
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
        if (source.Steps is not { } steps || Board.HomeSteps - steps is < 1 or > Situation.DiceSides || !situation.CanActNextTurn(source)) return 0;
        // Home needs an exact roll.
        return CapturesOnReachingHome(situation, source).Contains(victim.Ref)
            ? weights.Attack(situation.IsOwn(victim)) / Situation.DiceSides
            : 0;
    }

    public override IReadOnlyList<PawnRef> CapturesOnReachingHome(Situation situation, BotPawn source)
    {
        var enemies = situation.EnemiesOf(source).Where(enemy => enemy.IsOnTrack && !enemy.Traits.IsImmune)
            .OrderByDescending(enemy => enemy.Steps).ToList();
        return [.. enemies.Take(balance.StarvationCaptures(enemies.Count)).Select(enemy => enemy.Ref)];
    }
}
