using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot.AbilityUses;

/// <summary>What the bot expects from using an ability. The gain comes from the score of the situation after it.</summary>
internal abstract class AbilityUse
{
    /// <summary>Returns <c>false</c> when waiting for a later phase of the turn is better.</summary>
    public virtual bool IsGoodMoment(TurnPhase phase) => true;

    /// <summary>Turns that the ability costs, counted next to the used up use.</summary>
    public virtual int TurnsLost(Situation situation, LegalAction legal) => 0;

    /// <summary>Changes the situation the way the ability would, without the captures listed in <paramref name="legal"/>.</summary>
    /// <returns><c>false</c> when the action does not look like this ability.</returns>
    public abstract bool TryPreview(Situation after, UseAbility use, LegalAction legal);
}

/// <summary>Trades places with an ally instead of the roll.</summary>
internal sealed class SwapWithAlly : AbilityUse
{
    public override int TurnsLost(Situation situation, LegalAction legal) => 1;

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } ally) return false;
        after.Swap(use.Pawn, ally);
        return true;
    }
}

/// <summary>Puts a status on an enemy.</summary>
/// <param name="turns">How long the status lasts.</param>
internal sealed class HarmEnemy(StatusEffectId status, int turns) : AbilityUse
{
    /// <summary>The move may capture the target, so the shot waits until after the roll.</summary>
    public override bool IsGoodMoment(TurnPhase phase) => phase != TurnPhase.BeforeRoll;

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } enemy) return false;
        after.SetEffect(enemy, status, turns);
        return true;
    }
}

/// <summary>Puts statuses on the pawn itself, good and bad. What it is worth follows from them.</summary>
/// <param name="statuses">Each with how long it lasts.</param>
internal sealed class ChangeItself(params (StatusEffectId Id, int Turns)[] statuses) : AbilityUse
{
    /// <summary>The current turn counts, so it is wasted after the move.</summary>
    public override bool IsGoodMoment(TurnPhase phase) => phase == TurnPhase.BeforeRoll;

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        foreach (var (id, turns) in statuses) after.SetEffect(use.Pawn, id, turns);
        return true;
    }
}

/// <summary>Gives the player something of a fixed worth, whatever the board looks like.</summary>
/// <param name="worth">In tiles of progress.</param>
internal sealed class HelpNextMove(double worth) : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        after.AddWorth(worth);
        return true;
    }
}

internal sealed class SetTrap : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        after.PlaceTrap(use.Pawn);
        return true;
    }
}

/// <summary>Protects an own pawn, which is worth as much as the danger it is in.</summary>
/// <param name="turns">Rounds of the opponents that the shield lasts.</param>
internal sealed class ShieldAlly(int turns) : AbilityUse
{
    /// <summary>The move may take a pawn out of danger, or into it.</summary>
    public override bool IsGoodMoment(TurnPhase phase) => phase != TurnPhase.BeforeRoll;

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } ally) return false;
        // The current turn is not counted.
        after.SetEffect(ally, StatusEffects.Shield, turns + 1);
        return true;
    }
}

/// <summary>Makes the next move of an own pawn longer and gives it its ability back. The worth is not lost on the last tiles before home.</summary>
/// <param name="tiles">Added to the move.</param>
internal sealed class SpeedUpAlly(int tiles, BotWeights weights) : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } target || after[target] is not { IsOnTrack: true, Steps: { } steps } ally) return false;
        // Any roll moves the pawn at least 1 tile, and home stops it. A pawn that is already fast gets nothing more.
        var gained = ally.TurnsOf(StatusEffects.Speed) is null ? Math.Min(tiles, Board.HomeSteps - steps - 1) : 0;
        after.AddWorth(gained * weights.SpeedTile + (ally is { AbilityReady: false, ComesBack: true } ? weights.Renewal : 0));
        return true;
    }
}

/// <summary>Sends an enemy back to where it stood before its last move.</summary>
internal sealed class TurnBackMove : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } enemy || after[enemy] is not { Steps: { } steps, StepsBeforeMove: { } before }) return false;
        after.MoveBack(enemy, steps - before);
        return true;
    }
}

/// <summary>Sends an enemy back and stuns it instead of the roll. The pawn itself may move too.</summary>
internal sealed class ShootBack(int steps, int stunTurns) : AbilityUse
{
    public override int TurnsLost(Situation situation, LegalAction legal) => 1;

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } enemy) return false;
        after.Move(use.Pawn, legal.Destination);
        if (after.CanMoveBack(enemy, steps)) after.MoveBack(enemy, steps);
        if (after[enemy].IsOnTrack) after.SetEffect(enemy, StatusEffects.Stunned, stunTurns);
        return true;
    }
}

/// <summary>Pulls an enemy to the other side of the pawn. The captures listed in the action are all that happens when that tile is taken.</summary>
internal sealed class PullPast : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } enemy || after[use.Pawn] is not { IsOnTrack: true } pawn || !after[enemy].IsOnTrack && legal.Captures.Count == 0) return false;
        if (legal.Captures.Count > 0) return true;
        var isAhead = (after[enemy].Tile - pawn.Tile + Board.TrackLength) % Board.TrackLength < Board.TrackLength / 2;
        after.Move(enemy, new PawnLocation(PawnZone.Track, (pawn.Tile + (isAhead ? -1 : 1) + Board.TrackLength) % Board.TrackLength));
        return true;
    }
}

/// <summary>Takes the pawn to another tile without using the turn, and slows the target.</summary>
internal sealed class JumpAndSlow(int slowMoves) : AbilityUse
{
    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        if (use.Target is not { } enemy) return false;
        if (!after[enemy].Traits.IsImmune) after.SetEffect(enemy, StatusEffects.Slowed, slowMoves);
        after.Move(use.Pawn, legal.Destination);
        return true;
    }
}

/// <summary>Runs forward instead of the roll. A pawn that runs into a corner is stunned.</summary>
/// <param name="stunTurns">Turns that a stunned pawn loses.</param>
internal sealed class Rush(int stunTurns) : AbilityUse
{
    public override int TurnsLost(Situation situation, LegalAction legal) => EndsAtCorner(situation, legal) ? 1 + stunTurns : 1;

    /// <summary>The last track tile of the pawn works like a corner.</summary>
    private static bool EndsAtCorner(Situation situation, LegalAction legal) =>
        legal is { Captures.Count: 0, Destination: { Zone: PawnZone.Track } end, Action: UseAbility use }
        && (Board.TrackCorners.Contains(end.Index) || situation[use.Pawn].StepsAt(end) == Board.TrackTilesPerPawn - 1);

    public override bool TryPreview(Situation after, UseAbility use, LegalAction legal)
    {
        after.Move(use.Pawn, legal.Destination);
        return true;
    }
}
