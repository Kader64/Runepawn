using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.BoardObjects;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>Leaves a thing on the track tile from which the pawn moves by a roll, in place of what lies there. Start tiles stay empty.</summary>
internal sealed class LeaveBehind(BoardObject thing) : PassivePart
{
    public override void OnMoved(Play play, PawnState before)
    {
        if (before.Location.Zone == PawnZone.Track && !play.IsStartTile(before.Location.Index))
            play.PutObject(thing, before.Pawn, before.Location.Index);
    }
}
