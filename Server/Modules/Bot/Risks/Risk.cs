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
        // Whoever attacks a Trapper standing on its own trap is captured instead.
        if (situation.Traps.Any(trap => trap.Owner == victim.Ref && trap.TrackIndex == tile)) return 0;

        var attackers = situation.EnemiesOf(victim).Where(enemy => !enemy.Traits.CannotCapture && situation.CanActNextTurn(enemy)).ToList();
        // On a start tile only a pawn leaving its StartBase captures.
        if (Board.DuelStartTiles.Contains(tile))
            return attackers.Any(enemy => enemy.Steps is null && Board.DuelStartTiles[enemy.Ref.Seat] == tile) ? 1.0 / Situation.DiceSides : 0;

        return attackers.Select(enemy => enemy.DistanceTo(tile)).Where(distance => distance is >= 1 and <= Situation.DiceSides).Distinct().Count()
            / (double)Situation.DiceSides;
    }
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

/// <summary>The pawn walks into a trap. The bot knows only its own traps.</summary>
internal sealed class KnownTraps(BotWeights weights) : Risk
{
    public override double For(Situation situation, BotPawn victim)
    {
        if (victim.Traits.IsImmune) return 0;

        var approached = situation.Traps.Count(trap => trap.Owner.Seat != victim.Ref.Seat
            && situation[trap.Owner].Steps is not (null or Board.HomeSteps)
            && victim.DistanceTo(trap.TrackIndex) is { } distance && distance >= 1 && distance <= weights.TrapRange);
        return Math.Min(1, approached * weights.TrapHitChance);
    }
}
