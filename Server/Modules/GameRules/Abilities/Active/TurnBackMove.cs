using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Sends an enemy back to the tile where it stood before its last move, when that tile is behind it and free. The same move cannot be turned back
/// twice. Captures nobody, but the enemy can end up in a trap or in fire.
/// </summary>
internal sealed class TurnBackMove : ActiveEffect
{
    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        target!.StepsBeforeMove is { } before && before < target.Steps && play.CanStepBack(target, target.Steps.Value - before);

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.Walk(target!.Pawn, target.StepsBeforeMove!.Value);
        play.Update(play.Pawn(target.Pawn) with { StepsBeforeMove = null });
        play.EnterTile(target.Pawn);
    }
}
