using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Rules of one kind of thing that pawns leave on the board. The rulebook lists the kinds, and each finds its own objects in the
/// match state, so the engine does not know them.
/// </summary>
internal abstract class BoardObject
{
    /// <summary>Called for a pawn that ended its move on a new track tile, before it captures anyone there.</summary>
    /// <returns><c>true</c> when the pawn was captured, which ends its move.</returns>
    public virtual bool OnPawnEntered(Play play, PawnState pawn) => false;

    /// <summary>Called when a pawn was captured or entered home, so that its objects can disappear.</summary>
    public virtual void OnOwnerLeft(Play play, PawnRef owner) { }
}
