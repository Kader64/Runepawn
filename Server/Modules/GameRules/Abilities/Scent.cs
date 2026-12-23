using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>Wolf: longer moves while the nearest pawn ahead, anywhere on the track, is an enemy.</summary>
internal sealed class Scent(GameBalance balance) : Ability
{
    public override AbilityId Id => Contracts.Common.Abilities.Scent;
    public override AbilityKind Kind => AbilityKind.Passive;

    public override int BonusSteps(Play play, PawnState pawn) =>
        play.LookAhead(pawn, Board.TrackLength - 1) is { } sight && sight.Pawn.Pawn.Seat != pawn.Pawn.Seat
            ? balance.ScentBonusSteps
            : 0;
}
