using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>
/// Sets fire to enemies that start their turn near the pawn. <see cref="Burning"/> captures those that do not move away, and each
/// capture makes the area bigger by one tile.
/// </summary>
/// <param name="turns">Turns of the enemy until the capture.</param>
internal sealed class FireArea(int radius, int turns) : PassivePart
{
    public override void OnTurnStarted(Play play, PawnState pawn)
    {
        if (play.State.ActiveSeat == pawn.Pawn.Seat) return;

        foreach (var enemy in play.State.Seats[play.State.ActiveSeat].Pawns)
            if (Covers(play, radius, pawn, enemy) && !play.IsImmune(enemy) && enemy.Effects.All(effect => effect.Id != StatusEffects.Burning))
                play.AddEffect(enemy.Pawn, new StatusEffect(StatusEffects.Burning, turns, pawn.Pawn));
    }

    /// <summary>A stunned source does not burn.</summary>
    public static bool Covers(Play play, int radius, PawnState source, PawnState pawn) =>
        source.Location.Zone is PawnZone.Track or PawnZone.HomeLane
        && play.CanAct(source)
        && pawn.Location.Zone == PawnZone.Track
        && Math.Abs(play.Distance(pawn, source)) <= radius + source.Stacks;
}
