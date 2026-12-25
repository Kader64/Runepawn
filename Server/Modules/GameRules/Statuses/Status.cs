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

    /// <summary>The pawn cannot move by a roll or use its ability, and its passive ability does not work.</summary>
    public virtual bool PreventsActing => false;

    /// <summary>Nothing can capture the pawn.</summary>
    public virtual bool PreventsCapture => false;

    /// <summary>After a dice move that did not end in home. The roll is only for this pawn, and only one per turn.</summary>
    public virtual bool GivesExtraRoll => false;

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
        FireArea.Covers(play, radius, play.Pawn(effect.Source), pawn);

    public override void OnExpired(Play play, PawnState pawn, StatusEffect effect)
    {
        if (play.Capture(pawn.Pawn, effect.Source, CaptureCause.Fire)) play.AddStack(effect.Source);
    }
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

/// <summary>Extra rolls for a while. The pawn is captured at the end, unless it is on its home lane or in home by then.</summary>
internal sealed class Rage : Status
{
    public override bool GivesExtraRoll => true;

    // As everywhere, there is no capturing on the home lane.
    public override void OnExpired(Play play, PawnState pawn, StatusEffect effect)
    {
        if (pawn.Location.Zone == PawnZone.Track) play.Capture(pawn.Pawn, pawn.Pawn, CaptureCause.Rage);
    }
}
