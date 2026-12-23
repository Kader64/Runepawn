using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Statuses;

/// <summary>Rules of a status that stays on a pawn. The engine counts its turns and removes it when the pawn is captured.</summary>
internal abstract class Status
{
    /// <summary>After rolling a 6 the owner may remove it instead of moving.</summary>
    public virtual bool IsCuredBySix => false;

    public virtual bool EndsOnHomeLane => false;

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
