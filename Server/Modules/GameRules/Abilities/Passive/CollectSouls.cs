using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>Collects a stack for every captured pawn, also the player's own. A full collection gives an extra roll after each move.</summary>
/// <param name="limitByPlayers">Stacks of a full collection for each number of players.</param>
internal sealed class CollectSouls(IReadOnlyDictionary<int, int> limitByPlayers) : PassivePart
{
    public override int? MaxStacks(int players) => limitByPlayers[players];

    public override void OnPawnCaptured(Play play, PawnState pawn, PawnRef captured, PawnRef capturedBy)
    {
        if (pawn.Stacks < pawn.MaxStacks) play.AddStack(pawn.Pawn);
    }

    public override bool GivesExtraRoll(Play play, PawnState pawn) => pawn.Stacks >= pawn.MaxStacks;
}
