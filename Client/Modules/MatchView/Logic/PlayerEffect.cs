using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>An effect that waits for the next turns of a player, as the banner shows it.</summary>
/// <param name="Turns">How many turns it still lasts, <c>null</c> when it works once.</param>
/// <param name="Pawn">The only pawn on which it works, <c>null</c> when it works on every pawn.</param>
internal readonly record struct PlayerEffect(StatusEffectId Id, int? Turns = null, PawnTypeId? Pawn = null)
{
    /// <summary>The state has only effects for any pawn and one move so far.</summary>
    public static IReadOnlyList<PlayerEffect> Of(SeatState seat) => [.. seat.WaitingEffects.Select(id => new PlayerEffect(id))];
}
