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
            if (Covers(radius, pawn, enemy) && !play.IsImmune(enemy) && enemy.Effects.All(effect => effect.Id != StatusEffects.Burning))
                play.AddEffect(enemy.Pawn, new StatusEffect(StatusEffects.Burning, turns, pawn.Pawn));
    }

    public static bool Covers(int radius, PawnState source, PawnState pawn) =>
        source.Location.Zone == PawnZone.Track
        && pawn.Location.Zone == PawnZone.Track
        && Math.Abs(Track.Distance(source.Location.Index, pawn.Location.Index)) <= radius + source.Stacks;
}
