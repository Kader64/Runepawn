using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Statuses;

/// <summary>Rules of a status that stays on a pawn. The engine counts its turns and removes it when the pawn is captured.</summary>
internal abstract class Status
{
    /// <summary>After rolling a 6 the owner may remove it instead of moving.</summary>
    public virtual bool IsCuredBySix => false;

    /// <summary>The pawn cannot move by a roll or use its ability, and its passive ability does not work.</summary>
    public virtual bool PreventsActing => false;

    /// <summary>Nothing can capture the pawn.</summary>
    public virtual bool PreventsCapture => false;

    /// <summary>
    /// The counter holds moves of the pawn by a roll and not turns, so it waits as long as the pawn stands. An extra roll counts only the
    /// moves that gave one.
    /// </summary>
    public virtual bool CountsMoves => false;

    /// <summary>Tiles added to a move by a roll that starts on the track, for each point of <see cref="StatusEffect.Power"/>. The player cannot skip them.</summary>
    public virtual int AddedSteps => 0;

    /// <summary>After a dice move that did not end in home. The roll is only for this pawn, and only one per turn.</summary>
    public virtual bool GivesExtraRoll => false;

    /// <summary>What the status does comes at its end, so the one that ends sooner is the stronger one.</summary>
    public virtual bool IsStrongerWhenShorter => false;

    /// <summary>Called when the counter reaches zero, after the status is removed.</summary>
    public virtual void OnExpired(Play play, PawnState pawn, StatusEffect effect) { }
}

/// <summary>Captures the pawn at the end: poison, which a 6 cures, and bleeding, which it does not.</summary>
internal sealed class CapturesAtEnd(CaptureCause cause, bool isCuredBySix) : Status
{
    public override bool IsCuredBySix => isCuredBySix;
    public override bool IsStrongerWhenShorter => true;

    public override void OnExpired(Play play, PawnState pawn, StatusEffect effect) =>
        play.Capture(pawn.Pawn, effect.Source, cause);
}

internal sealed class Stunned : Status
{
    public override bool PreventsActing => true;
}

/// <summary>Protects from every capture. The other statuses keep working, but the end of one cannot take the pawn off the board.</summary>
internal sealed class Shield : Status
{
    public override bool PreventsCapture => true;
}

internal sealed class ExtraRoll : Status
{
    public override bool CountsMoves => true;
    public override bool GivesExtraRoll => true;
}

/// <summary>Speed or slowness.</summary>
/// <param name="steps">Below zero for a shorter move. A pawn that would not move at all has to stay.</param>
internal sealed class ChangedMove(int steps) : Status
{
    public override bool CountsMoves => true;
    public override int AddedSteps => steps;
}
