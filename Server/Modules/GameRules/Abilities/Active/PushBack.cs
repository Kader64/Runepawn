using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Sends an enemy back along its path to a free tile, which is not before its start tile. Captures nobody, but the enemy can end up in
/// a trap or in fire.
/// </summary>
internal sealed class PushBack(int steps) : ActiveEffect
{
    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) =>
        target!.Steps >= steps && play.PawnOnTrack(play.Locate(target.Pawn.Seat, target.Steps.Value - steps).Index) is null;

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        play.Walk(target!.Pawn, target.Steps!.Value - steps);
        play.EnterTile(target.Pawn);
    }
}
