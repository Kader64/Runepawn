using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>Entering home captures enemies on the track, starting with the most advanced ones. Immune and shielded pawns are not counted.</summary>
/// <param name="ability">Announced to the players when it captures someone.</param>
internal sealed class CaptureOnReachingHome(AbilityId ability, Amount amount) : PassivePart
{
    public override void OnReachedHome(Play play, PawnState pawn)
    {
        var enemies = play.Pawns
            .Where(enemy => enemy.Pawn.Seat != pawn.Pawn.Seat && enemy.Location.Zone == PawnZone.Track && !play.IsImmune(enemy) && !play.IsShielded(enemy))
            .OrderByDescending(enemy => enemy.Steps)
            .ToList();
        if (enemies.Count == 0) return;

        play.Emit(new AbilityUsed(pawn.Pawn, ability, null));
        foreach (var enemy in enemies.Take(amount.Of(enemies.Count))) play.Capture(enemy.Pawn, pawn.Pawn, CaptureCause.Starvation);
    }
}
