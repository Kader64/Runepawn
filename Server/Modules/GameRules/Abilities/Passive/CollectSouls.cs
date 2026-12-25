using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.Abilities.Passive;

/// <summary>Collects a stack for every captured pawn, also the player's own. A full collection turns into an extra roll after each move.</summary>
/// <param name="limitByPlayers">Stacks of a full collection for each number of players.</param>
internal sealed class CollectSouls(IReadOnlyDictionary<int, int> limitByPlayers) : PassivePart
{
    public override int? MaxStacks(int players) => limitByPlayers[players];

    public override void OnPawnCaptured(Play play, PawnState pawn, PawnRef captured, PawnRef capturedBy)
    {
        // One collection is enough until the pawn is captured. The roll for leaving the start base ends by itself.
        if (pawn.Effects.Any(effect => effect is { TurnsLeft: null } && effect.Id == StatusEffects.ExtraRoll)) return;

        play.AddStack(pawn.Pawn);
        if (pawn.Stacks + 1 < pawn.MaxStacks) return;
        play.SetStacks(pawn.Pawn, 0);
        play.AddEffect(pawn.Pawn, new StatusEffect(StatusEffects.ExtraRoll, null, pawn.Pawn));
    }
}
