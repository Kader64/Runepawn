using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>
/// A captured pawn may return at once to its own start tile, if the tile is free. Every enemy that it captured in this life makes
/// that more likely.
/// </summary>
/// <param name="chance">Without stacks, in percent.</param>
/// <param name="chancePerStack">In percent.</param>
internal sealed class RiseAgain(int chance, int chancePerStack) : PassivePart
{
    private const int Certain = 100;

    /// <summary>As many as make the return certain. More would mean nothing.</summary>
    public override int? MaxStacks(int players) => chancePerStack > 0 ? (Certain - chance + chancePerStack - 1) / chancePerStack : 0;

    public override void OnPawnCaptured(Play play, PawnState pawn, PawnRef captured, PawnRef capturedBy)
    {
        if (capturedBy == pawn.Pawn && captured.Seat != pawn.Pawn.Seat && pawn.Stacks < pawn.MaxStacks) play.AddStack(pawn.Pawn);
    }

    public override void OnCaptured(Play play, PawnState before)
    {
        var pawn = before.Pawn;
        if (play.PawnOnTrack(play.Locate(pawn.Seat, 0).Index) is not null || play.Draw(Certain) >= Chance(before.Stacks)) return;

        var to = play.Place(pawn, 0);
        play.Emit(new PawnReborn(pawn, to));
    }

    private int Chance(int stacks) => chance + stacks * chancePerStack;
}
