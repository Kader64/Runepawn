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
        return 1 - attackers.GroupBy(enemy => enemy.Ref.Seat).Aggregate(1.0, (safe, pawns) => safe * (1 - ChanceOfRoll(pawns, tile)));
    }

    private static double ChanceOfRoll(IEnumerable<BotPawn> pawns, int tile) =>
        pawns.Select(pawn => RollTo(pawn, tile)).Where(distance => distance is >= 1 and <= Situation.DiceSides).Distinct().Count()
        / (double)Situation.DiceSides;

    /// <summary>A pawn leaves its StartBase with a 6.</summary>
    private static int? RollTo(BotPawn enemy, int tile) =>
        enemy.Steps is null && enemy.TileAt(0) == tile ? Situation.DiceSides : enemy.DistanceTo(tile);
}

/// <summary>Poison works before the pawn reaches its home lane, which would cure it.</summary>
internal sealed class PoisonRunsOut(BotWeights weights) : Risk
{
    public override double For(Situation situation, BotPawn victim)
    {
        if (victim.TurnsOf(StatusEffects.Poison) is not { } turns) return 0;

        var tilesToSafety = Board.TrackTilesPerPawn - victim.Steps!.Value;
        return weights.Poison * Math.Clamp(1 - turns * weights.TilesPerTurn / tilesToSafety, 0, 1);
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
