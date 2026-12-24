using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot.Risks;

/// <summary>A way to lose a pawn that every pawn has to reckon with.</summary>
internal abstract class Risk
{
    /// <summary>Weighted chance that the pawn on the track is captured this way: 0 when it is safe, about 1 when it is lost.</summary>
    public abstract double For(Situation situation, BotPawn victim);
}

/// <summary>An enemy roll reaches the pawn.</summary>
internal sealed class EnemyRoll(BotWeights weights) : Risk
{
    public override double For(Situation situation, BotPawn victim) => weights.Attack(situation.IsOwn(victim)) * Chance(situation, victim);

    private static double Chance(Situation situation, BotPawn victim)
    {
        var tile = victim.Tile;
        var attackers = situation.EnemiesOf(victim)
            // Whoever attacks a pawn standing on a trap of its player is captured instead.
            .Where(enemy => !enemy.Traits.CannotCapture && situation.CanActNextTurn(enemy) && !situation.IsTrapped(enemy, tile));
        // Every enemy player has a roll of their own.
        return 1 - attackers.GroupBy(enemy => enemy.Ref.Seat).Aggregate(1.0, (safe, pawns) => safe * (1 - ChanceOfRoll(pawns, tile, situation.TilesPerDot)));
    }

    private static double ChanceOfRoll(IEnumerable<BotPawn> pawns, int tile, int tilesPerDot) =>
        pawns.Select(pawn => RollTo(pawn, tile, tilesPerDot)).Where(roll => roll is >= 1 and <= Situation.DiceSides).Distinct().Count()
        / (double)Situation.DiceSides;

    /// <summary>A pawn leaves its StartBase with a 6.</summary>
    private static int? RollTo(BotPawn enemy, int tile, int tilesPerDot) =>
        enemy.Steps is null && enemy.TileAt(0) == tile ? Situation.DiceSides
        : enemy.DistanceTo(tile) is { } distance && distance % tilesPerDot == 0 ? distance / tilesPerDot
        : null;
}

/// <summary>Poison works before the pawn reaches its home lane, which would cure it.</summary>
internal sealed class PoisonRunsOut(BotWeights weights) : Risk
{
    public override double For(Situation situation, BotPawn victim)
    {
        if (victim.TurnsOf(StatusEffects.Poison) is not { } turns) return 0;

        var tilesToSafety = Board.TrackTilesPerPawn - victim.Steps!.Value;
        return weights.Poison * Math.Clamp(1 - turns * weights.TilesPerTurn * situation.TilesPerDot / tilesToSafety, 0, 1);
    }
}

/// <summary>A Berserker does not reach its home lane before its rage ends.</summary>
internal sealed class RageRunsOut : Risk
{
    private const int RollsPerTurn = 2;

    public override double For(Situation situation, BotPawn victim) => victim.TurnsOf(StatusEffects.Rage) is { } turns
        ? 1 - ChanceToTravel(Board.TrackTilesPerPawn - victim.Steps!.Value, situation.TurnsAhead(victim, turns) * RollsPerTurn, situation.TilesPerDot)
        : 0;

    /// <summary>Chance that this many rolls add up to the distance, when nothing stands in the way.</summary>
    private static double ChanceToTravel(int tiles, int rolls, int tilesPerDot)
    {
        // Chance of every sum so far. Everything that is far enough counts as the last one.
        var sums = new double[tiles + 1];
        sums[0] = 1;
        for (var roll = 0; roll < rolls; roll++)
        {
            var next = new double[tiles + 1];
            for (var sum = 0; sum <= tiles; sum++)
                for (var value = 1; value <= Situation.DiceSides; value++)
                    next[Math.Min(tiles, sum + value * tilesPerDot)] += sums[sum] / Situation.DiceSides;
            sums = next;
        }
        return sums[tiles];
    }
}

/// <summary>An enemy has to walk into a trap. The bot itself sees every trap and goes around it.</summary>
internal sealed class TrapsAhead(BotWeights weights) : Risk
{
    public override double For(Situation situation, BotPawn victim)
    {
        if (victim.Traits.IsImmune || situation.IsOwn(victim)) return 0;

        var approached = situation.Traps.Count(trap => trap.Owner.Seat != victim.Ref.Seat
            && situation[trap.Owner].Steps is not (null or Board.HomeSteps)
            && victim.DistanceTo(trap.TrackIndex) is { } distance && distance >= 1 && distance <= weights.TrapRange);
        return Math.Min(1, approached * weights.TrapHitChance);
    }
}
