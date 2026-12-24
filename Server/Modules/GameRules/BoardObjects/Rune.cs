using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Gives a shield to the first pawn of its player that stops on it, and disappears. Every player sees it. It disappears also when the
/// pawn that placed it is captured or enters home.
/// </summary>
/// <param name="shieldTurns">Rounds of the opponents that the shield lasts.</param>
internal sealed class Rune(int shieldTurns) : BoardObject
{
    public override bool IsOn(Play play, int trackIndex) => play.State.Runes.Any(rune => rune.TrackIndex == trackIndex);

    public override void Place(Play play, PawnRef owner, int trackIndex)
    {
        play.State = play.State with { Runes = [.. play.State.Runes, new RuneState(owner, trackIndex)] };
        play.Emit(new RunePlaced(owner, trackIndex));
    }

    public override bool OnPawnEntered(Play play, PawnState pawn)
    {
        if (play.State.Runes.FirstOrDefault(rune => rune.TrackIndex == pawn.Location.Index && rune.Owner.Seat == pawn.Pawn.Seat) is not { } rune) return false;

        play.State = play.State with { Runes = [.. play.State.Runes.Where(r => r != rune)] };
        play.Emit(new RuneUsed(rune.Owner, rune.TrackIndex, pawn.Pawn));
        // The end of the player's own turn also counts, so a pawn that got here in it needs one turn more.
        var turns = play.State.ActiveSeat == pawn.Pawn.Seat ? shieldTurns + 1 : shieldTurns;
        play.AddEffect(pawn.Pawn, new StatusEffect(StatusEffects.Shield, turns, rune.Owner));
        return false;
    }

    public override void OnOwnerLeft(Play play, PawnRef owner)
    {
        foreach (var rune in play.State.Runes.Where(r => r.Owner == owner)) play.Emit(new RuneRemoved(owner, rune.TrackIndex));
        play.State = play.State with { Runes = [.. play.State.Runes.Where(r => r.Owner != owner)] };
    }
}
