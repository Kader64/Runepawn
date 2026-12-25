using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules.BoardObjects;

/// <summary>
/// Rules of one kind of thing that pawns leave on the board. The rulebook lists the kinds, and each finds its own objects in the
/// match state, so the engine does not know them.
/// </summary>
internal abstract class BoardObject
{
    /// <summary>One of these, left by a pawn of this player, lies on the track tile.</summary>
    public virtual bool IsOn(Play play, int trackIndex, int seat) => false;

    /// <summary>Takes it away from the tile, because another thing takes its place.</summary>
    public virtual void Remove(Play play, int trackIndex) { }

    /// <summary>Leaves a new one on a tile. Use <see cref="Play.PutObject"/>, which first removes what lies there.</summary>
    public virtual void Place(Play play, PawnRef owner, int trackIndex) =>
        throw new NotSupportedException($"No pawn can leave a {GetType().Name}.");

    /// <summary>Called for a pawn that ended its move on a new track tile, before it captures anyone there.</summary>
    /// <returns><c>true</c> when the pawn was captured, which ends its move.</returns>
    public virtual bool OnPawnEntered(Play play, PawnState pawn) => false;

    /// <summary>Tells the preview of a move whether <see cref="OnPawnEntered"/> would capture the pawn on this track tile.</summary>
    public virtual bool WouldCapture(Play play, PawnState pawn, int trackIndex) => false;

    /// <summary>Called when a turn starts, before passive abilities work.</summary>
    public virtual void OnTurnStarted(Play play) { }

    /// <summary>Called when a pawn was captured or entered home, so that its objects can disappear.</summary>
    public virtual void OnOwnerLeft(Play play, PawnRef owner) { }
}
