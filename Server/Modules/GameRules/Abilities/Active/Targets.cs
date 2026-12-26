using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Active;

/// <summary>Pawns the ability can be aimed at, which are always on the track: so neither in the start base nor in home. A single <c>null</c> means that it needs no target.</summary>
internal delegate IEnumerable<PawnState?> Targeting(Play play, PawnState user);

internal static class Targets
{
    public static readonly Targeting None = (_, _) => [null];

    public static readonly Targeting EnemiesOnTrack = (play, user) =>
        play.Pawns.Where(pawn => pawn.Pawn.Seat != user.Pawn.Seat && pawn.Location.Zone == PawnZone.Track);

    public static readonly Targeting OwnOnTrack = (play, user) =>
        play.Pawns.Where(pawn => pawn.Pawn.Seat == user.Pawn.Seat && pawn.Location.Zone == PawnZone.Track);

    public static readonly Targeting AlliesOnTrack = (play, user) =>
        play.Pawns.Where(pawn => pawn.Pawn.Seat == user.Pawn.Seat && pawn.Pawn != user.Pawn && pawn.Location.Zone == PawnZone.Track);
}
