using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>A rule that a pawn changes just by being in play. A commander can give the same parts to all pawns of the player.</summary>
internal abstract class PassivePart
{
    public virtual bool AllowsCapturing => true;
    public virtual bool GivesImmunity => false;

    /// <summary>Tiles added to a dice move that starts on the track.</summary>
    public virtual int BonusSteps(Play play, PawnState pawn) => 0;
}

/// <summary>The pawn cannot capture, so an enemy blocks its move.</summary>
internal sealed class CannotCapture : PassivePart
{
    public override bool AllowsCapturing => false;
}

/// <summary>Harmful statuses and traps do not affect the pawn. It can still be captured by a move.</summary>
internal sealed class ImmuneToNegativeEffects : PassivePart
{
    public override bool GivesImmunity => true;
}

/// <summary>Longer moves while the condition holds.</summary>
internal sealed class ExtraSteps(int steps, Condition condition) : PassivePart
{
    public override int BonusSteps(Play play, PawnState pawn) => condition(play, pawn) ? steps : 0;
}
