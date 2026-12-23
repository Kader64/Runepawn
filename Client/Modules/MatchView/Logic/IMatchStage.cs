using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>The board. Every task ends when its animation does and is cancelled when a new snapshot arrives.</summary>
internal interface IMatchStage
{
    /// <summary>Puts everything where the state says, without animations.</summary>
    void ShowState(GameView view);

    Task RollDiceAsync(int seat, int value, CancellationToken cancellation);
    Task MovePawnAsync(PawnRef pawn, PawnLocation from, PawnLocation to, CancellationToken cancellation);
    Task LeaveBaseAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation);

    /// <summary>All pawns disappear and appear at the same time.</summary>
    Task TeleportAsync(IReadOnlyList<(PawnRef Pawn, PawnLocation To)> pawns, CancellationToken cancellation);

    Task CaptureAsync(PawnRef pawn, CancellationToken cancellation);
    Task ReachHomeAsync(PawnRef pawn, CancellationToken cancellation);
    Task UseAbilityAsync(PawnRef pawn, AbilityId ability, PawnRef? target, CancellationToken cancellation);
    /// <param name="pawn">The pawn that carries out the order, <c>null</c> when the die is rolled again.</param>
    Task UseCommanderAsync(CommanderId commander, PawnRef? pawn, PawnRef? target, CancellationToken cancellation);

    /// <summary>What the pawn's ability has collected.</summary>
    void SetStacks(PawnRef pawn, int stacks);

    /// <param name="turnsLeft"><c>null</c> removes the effect.</param>
    void SetEffect(PawnRef pawn, StatusEffectId effect, int? turnsLeft);

    /// <param name="ownerSeat"><c>null</c> removes the trap.</param>
    void SetTrap(int trackIndex, int? ownerSeat);
    Task TriggerTrapAsync(int trackIndex, CancellationToken cancellation);

    Task WaitAsync(double seconds, CancellationToken cancellation);

    /// <summary>Playback speed, 1 is normal.</summary>
    void SetSpeed(float speed);
}
