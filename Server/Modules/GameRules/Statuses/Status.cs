using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities.Passive;

namespace Runepawn.Server.GameRules.Statuses;

/// <summary>Rules of a status that stays on a pawn. The engine counts its turns and removes it when the pawn is captured.</summary>
internal abstract class Status
{
    /// <summary>After rolling a 6 the owner may remove it instead of moving.</summary>
    public virtual bool IsCuredBySix => false;

    public virtual bool EndsOnHomeLane => false;

    /// <summary>Ends when the pawn changes its tile in any way.</summary>
    public virtual bool EndsOnMove => false;

    /// <summary>The pawn cannot move by a roll or use its ability.</summary>
    public virtual bool PreventsActing => false;

    /// <summary>Checked after every action. The status is removed when its cause is gone.</summary>
    public virtual bool StillHolds(Play play, PawnState pawn, StatusEffect effect) => true;

    /// <summary>Called when the counter reaches zero, after the status is removed.</summary>
    public virtual void OnExpired(Play play, PawnState pawn, StatusEffect effect) { }
}

/// <summary>Captures the pawn at the end.</summary>
internal sealed class Poison : Status
{
    public override bool IsCuredBySix => true;
    public override bool EndsOnHomeLane => true;

    public override void OnExpired(Play play, PawnState pawn, StatusEffect effect) =>
        play.Capture(pawn.Pawn, effect.Source, CaptureCause.Poison);
}

/// <summary>Captures a pawn that stays in the <see cref="FireArea"/> of its source, which then grows.</summary>
internal sealed class Burning(int radius) : Status
{
    public override bool EndsOnMove => true;

    public override bool StillHolds(Play play, PawnState pawn, StatusEffect effect) =>
        FireArea.Covers(radius, play.Pawn(effect.Source), pawn);

    public override void OnExpired(Play play, PawnState pawn, StatusEffect effect)
    {
        play.Capture(pawn.Pawn, effect.Source, CaptureCause.Fire);
        play.AddStack(effect.Source);
    }
}

internal sealed class Stunned : Status
{
    public override bool PreventsActing => true;
}
