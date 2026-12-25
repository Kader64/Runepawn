using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>
/// Pulls the nearest enemy ahead or behind to the tile on the other side of the pawn. When another pawn stands there, the enemy is
/// pulled onto the pawn itself and captured. It cannot be pulled off its own path, and a shielded one only to a free tile.
/// </summary>
/// <param name="range">How far the pawn sees in each direction, in tiles.</param>
internal sealed class PullPast(int range) : ActiveEffect
{
    /// <param name="Steps">Value of <see cref="PawnState.Steps"/> of the enemy after the pull.</param>
    private sealed record Route(int Steps, bool IsCaptured);

    public override bool IsNegative => true;

    public override bool CanApply(Play play, PawnState user, PawnState? target) => Plan(play, user, target!) is not null;

    public override IReadOnlyList<PawnRef> Captures(Play play, PawnState user, PawnState? target) =>
        Plan(play, user, target!)!.IsCaptured ? [target!.Pawn] : [];

    public override void Apply(Play play, PawnState user, PawnState? target)
    {
        var route = Plan(play, user, target!)!;
        play.Walk(target!.Pawn, route.Steps);
        // On the pawn's own tile nothing else can work first.
        if (route.IsCaptured) play.Capture(target.Pawn, user.Pawn, CaptureCause.Hook);
        else play.EnterTile(target.Pawn);
    }

    private Route? Plan(Play play, PawnState user, PawnState target)
    {
        if (user.Location.Zone != PawnZone.Track) return null;

        int toUser;
        if (play.LookAhead(user, range) is { } ahead && ahead.Pawn.Pawn == target.Pawn) toUser = -ahead.Distance;
        else if (play.LookBehind(user, range) is { } behind && behind.Pawn.Pawn == target.Pawn) toUser = behind.Distance;
        else return null;

        var past = target.Steps!.Value + toUser + Math.Sign(toUser);
        // Both tiles have to be on the path of the enemy: after its start tile and before its home lane.
        if (past is < 0 or >= Board.TrackTilesPerPawn) return null;
        if (play.PawnOnTrack(play.Locate(target.Pawn.Seat, past).Index) is null) return new Route(past, false);
        return play.IsShielded(target) ? null : new Route(past - Math.Sign(toUser), true);
    }
}
