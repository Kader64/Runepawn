using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>
/// At the start of its owner's turn pulls enemy pawns near it, forward or back, and captures those that reach it. So after the pawn
/// moves, the enemies have a whole turn to get away. An enemy stays when the next tile is taken or not on its path, and
/// a shielded one stops next to the pawn. From her home lane a Siren pulls them only up to the last track tile before it.
/// </summary>
/// <param name="ability">Announced to the players when it pulls someone.</param>
internal sealed class PullEnemies(AbilityId ability, int range, int steps) : PassivePart
{
    public override void MovePawnsAtTurnStart(Play play, PawnState pawn)
    {
        if (play.State.ActiveSeat != pawn.Pawn.Seat) return;

        // The nearest go first and make room for those behind them.
        var enemies = play.Pawns
            .Where(enemy => enemy.Pawn.Seat != pawn.Pawn.Seat && enemy.Location.Zone == PawnZone.Track && !play.IsImmune(enemy))
            .Where(enemy => Math.Abs(play.Distance(enemy, pawn)) <= range)
            .OrderBy(enemy => Math.Abs(play.Distance(enemy, pawn)));
        var announced = false;
        foreach (var enemy in enemies.Select(enemy => enemy.Pawn).ToList()) Pull(play, pawn, enemy, ref announced);
    }

    private void Pull(Play play, PawnState siren, PawnRef enemy, ref bool announced)
    {
        var start = play.Pawn(enemy);
        var direction = Math.Sign(play.Distance(start, siren));
        var position = start.Steps!.Value;
        var reached = false;
        // Nobody can follow the Siren into her home lane.
        var end = siren.Location.Zone == PawnZone.HomeLane ? play.Locate(siren.Pawn.Seat, Board.TrackTilesPerPawn - 1) : siren.Location;
        for (var i = 0; i < steps && !reached; i++)
        {
            if (play.Locate(enemy.Seat, position) == end) break;
            var next = position + direction;
            if (next is < 0 or >= Board.TrackTilesPerPawn) break;
            var occupant = play.PawnOnTrack(play.Locate(enemy.Seat, next).Index);
            if (occupant is not null && (occupant.Pawn != siren.Pawn || play.IsShielded(start))) break;
            reached = occupant is not null;
            if (!reached) position = next;
        }

        if (position == start.Steps && !reached) return;
        if (!announced) play.Emit(new AbilityUsed(siren.Pawn, ability, null));
        announced = true;

        if (position != start.Steps)
        {
            play.Walk(enemy, position);
            if (play.EnterTile(enemy)) return;
        }
        if (reached) play.Capture(enemy, siren.Pawn, CaptureCause.Siren);
    }
}
