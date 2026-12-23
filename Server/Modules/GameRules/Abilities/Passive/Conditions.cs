using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>When a passive part works. The pawn stands on the track.</summary>
internal delegate bool Condition(Play play, PawnState pawn);

internal static class Conditions
{
    /// <summary>The nearest pawn ahead, anywhere on the track, is an enemy.</summary>
    public static readonly Condition SeesEnemy = (play, pawn) =>
        play.LookAhead(pawn, Board.TrackLength - 1) is { } sight && sight.Pawn.Pawn.Seat != pawn.Pawn.Seat;
}
