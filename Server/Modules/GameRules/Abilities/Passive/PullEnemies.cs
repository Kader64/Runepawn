using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>
/// At the start of the enemy's turn pulls their pawns near it, forward or back, and captures those that reach it. A pawn stays when
/// the next tile is taken or not on its path, and on a start tile, which protects it.
/// </summary>
/// <param name="ability">Announced to the players when it pulls someone.</param>
internal sealed class PullEnemies(AbilityId ability, int range, int steps) : PassivePart
{
    public override void MovePawnsAtTurnStart(Play play, PawnState pawn)
    {
        if (play.State.ActiveSeat == pawn.Pawn.Seat) return;

        // The nearest go first and make room for those behind them.
        var enemies = play.State.Seats[play.State.ActiveSeat].Pawns
            .Where(enemy => enemy.Location.Zone == PawnZone.Track && !play.IsImmune(enemy))
            .Where(enemy => Math.Abs(Distance(enemy, pawn)) <= range)
            .OrderBy(enemy => Math.Abs(Distance(enemy, pawn)));
        var announced = false;
        foreach (var enemy in enemies.Select(enemy => enemy.Pawn).ToList()) Pull(play, pawn, enemy, ref announced);
    }

    private void Pull(Play play, PawnState siren, PawnRef enemy, ref bool announced)
    {
        var start = play.Pawn(enemy);
        if (Track.IsStartTile(start.Location.Index)) return;

        var direction = Math.Sign(Distance(start, siren));
        var position = start.Steps!.Value;
        var reached = false;
        for (var i = 0; i < steps && !reached; i++)
        {
            var next = position + direction;
            if (next is < 0 or >= Board.TrackTilesPerPawn) break;
            var occupant = play.PawnOnTrack(Track.Locate(enemy.Seat, next).Index);
            if (occupant is not null && occupant.Pawn != siren.Pawn) break;
            reached = occupant is not null;
            if (!reached) position = next;
        }

        if (position == start.Steps && !reached) return;
        if (!announced) play.Emit(new AbilityUsed(siren.Pawn, ability, null));
        announced = true;

        if (position != start.Steps)
        {
            play.Walk(enemy, position);
            if (play.TriggerTrap(enemy)) return;
        }
        if (reached) play.Capture(enemy, siren.Pawn, CaptureCause.Siren);
    }

    private static int Distance(PawnState from, PawnState to) => Track.Distance(from.Location.Index, to.Location.Index);
}
