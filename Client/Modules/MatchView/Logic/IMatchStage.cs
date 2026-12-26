using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>What a pawn can leave on a track tile.</summary>
internal enum BoardObjectKind
{
    Trap,
    Fire,
}

/// <summary>One thing on the board, as the state has it.</summary>
internal readonly record struct BoardObject(BoardObjectKind Kind, int TrackIndex, int OwnerSeat)
{
    /// <summary>Everything that lies on the board. A new kind needs only a line here.</summary>
    public static IEnumerable<BoardObject> In(GameView view) =>
    [
        .. view.Traps.Select(trap => new BoardObject(BoardObjectKind.Trap, trap.TrackIndex, trap.Owner.Seat)),
        .. view.Fires.Select(fire => new BoardObject(BoardObjectKind.Fire, fire.TrackIndex, fire.Owner.Seat)),
    ];
}

/// <summary>The board. Every task ends when its animation does and is cancelled when a new snapshot arrives.</summary>
internal interface IMatchStage
{
    /// <summary>Puts everything where the state says, without animations.</summary>
    void ShowState(GameView view);

    /// <summary>The die of an opponent. The viewer's is a part of the panels.</summary>
    /// <param name="isSure">The 6 was guaranteed.</param>
    Task RollDiceAsync(int seat, int value, bool isSure, CancellationToken cancellation);
    Task MovePawnAsync(PawnRef pawn, PawnLocation from, PawnLocation to, CancellationToken cancellation);
    Task LeaveBaseAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation);

    /// <summary>All pawns disappear and appear at the same time.</summary>
    Task TeleportAsync(IReadOnlyList<(PawnRef Pawn, PawnLocation To)> pawns, CancellationToken cancellation);

    /// <summary>A captured pawn comes from its start base straight to the start tile.</summary>
    Task RebornAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation);

    Task CaptureAsync(PawnRef pawn, CancellationToken cancellation);
    Task ReachHomeAsync(PawnRef pawn, CancellationToken cancellation);
    Task UseAbilityAsync(PawnRef pawn, AbilityId ability, PawnRef? target, CancellationToken cancellation);
    /// <param name="pawn">The pawn that carries out the order, <c>null</c> when the commander works on the die.</param>
    Task UseCommanderAsync(int seat, CommanderId commander, PawnRef? pawn, PawnRef? target, CancellationToken cancellation);

    /// <summary>What the pawn's ability has collected.</summary>
    void SetStacks(PawnRef pawn, int stacks);

    void SetEffect(PawnRef pawn, StatusEffect effect);
    /// <summary>An effect that the pawn already has comes closer to its end.</summary>
    void CountEffect(PawnRef pawn, StatusEffectId effect, int turnsLeft);
    void RemoveEffect(PawnRef pawn, StatusEffectId effect);

    /// <summary>A tile has room for one thing.</summary>
    void PutObject(BoardObjectKind kind, int trackIndex, int ownerSeat);
    void RemoveObject(int trackIndex);
    /// <summary>The thing works on the pawn that stopped on it and disappears.</summary>
    Task UseObjectAsync(int trackIndex, CancellationToken cancellation);

    /// <summary>A player has brought the last pawn home.</summary>
    void Celebrate(int seat);

    /// <summary>The camera goes to the home of a player. It does not come back.</summary>
    /// <param name="isFestive">The pawns jump in confetti.</param>
    Task PlayEndingAsync(int seat, bool isFestive, CancellationToken cancellation);

    Task WaitAsync(double seconds, CancellationToken cancellation);

    /// <summary>Playback speed, 1 is normal.</summary>
    void SetSpeed(float speed);
}
