using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>A rule that a pawn changes just by being in play. A commander can give the same parts to all pawns of the player.</summary>
internal abstract class PassivePart
{
    public virtual bool AllowsCapturing => true;
    public virtual bool GivesImmunity => false;

    /// <summary><c>null</c> when it collects nothing or without a limit.</summary>
    public virtual int? MaxStacks(int players) => null;

    /// <summary>Tiles added to a dice move that starts on the track.</summary>
    public virtual int BonusSteps(Play play, PawnState pawn) => 0;

    /// <summary>After a dice move that did not end in home. The roll is only for this pawn, and only one per turn.</summary>
    public virtual bool GivesExtraRoll(Play play, PawnState pawn) => false;

    /// <summary>Called after a dice move of the pawn that did not end in home, unless something on its new tile captured it.</summary>
    /// <param name="before">The pawn as it was before the move, on the track or the home lane.</param>
    public virtual void OnMoved(Play play, PawnState before) { }

    /// <summary>Called for a pawn on the track or the home lane when a turn of any player starts, before <see cref="OnTurnStarted"/>. Moves other pawns.</summary>
    public virtual void MovePawnsAtTurnStart(Play play, PawnState pawn) { }

    /// <summary>Called for a pawn on the track or the home lane when a turn of any player starts and all pawns are in their places.</summary>
    public virtual void OnTurnStarted(Play play, PawnState pawn) { }

    /// <summary>Called for a pawn on the track or the home lane after another pawn of any player was captured.</summary>
    public virtual void OnPawnCaptured(Play play, PawnState pawn, PawnRef captured, PawnRef capturedBy) { }

    /// <summary>Called when the pawn itself was captured and everything else about it is done.</summary>
    /// <param name="before">The pawn as it was right before the capture.</param>
    public virtual void OnCaptured(Play play, PawnState before) { }

    /// <summary>Called when the pawn enters home and the match goes on.</summary>
    public virtual void OnReachedHome(Play play, PawnState pawn) { }
}

/// <summary>The pawn cannot capture, so an enemy blocks its move.</summary>
internal sealed class CannotCapture : PassivePart
{
    public override bool AllowsCapturing => false;
}

/// <summary>Enemy abilities and traps do not affect the pawn. It can still be captured by a move.</summary>
internal sealed class ImmuneToNegativeEffects : PassivePart
{
    public override bool GivesImmunity => true;
}

/// <summary>Longer moves while the condition holds.</summary>
internal sealed class ExtraSteps(int steps, Condition condition) : PassivePart
{
    public override int BonusSteps(Play play, PawnState pawn) => condition(play, pawn) ? steps : 0;
}
