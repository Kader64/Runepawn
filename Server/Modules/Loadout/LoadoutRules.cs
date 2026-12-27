using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Loadout;

internal sealed record OwnedItems(IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders);

internal static class LoadoutRules
{
    /// <summary>Returns the first broken rule, or <c>null</c> when the loadout is ready to play.</summary>
    public static Error? ValidateForMatch(PlayerLoadout loadout, OwnedItems owned)
    {
        if (loadout.Pawns.Count < PlayerLoadout.PawnCount)
            return new Error(ErrorCode.LoadoutIncomplete, $"A loadout has {PlayerLoadout.PawnCount} pawns, got {loadout.Pawns.Count}.");
        if (loadout.Commander is null)
            return new Error(ErrorCode.LoadoutIncomplete, "The commander is missing.");
        return Validate(loadout, owned);
    }

    /// <summary>Returns the first broken rule, or <c>null</c> when the loadout can be saved. Pawns and the commander may be missing.</summary>
    public static Error? Validate(PlayerLoadout loadout, OwnedItems owned)
    {
        if (loadout.Pawns.Count > PlayerLoadout.PawnCount)
            return new Error(ErrorCode.InvalidRequest, $"A loadout has {PlayerLoadout.PawnCount} pawns, got {loadout.Pawns.Count}.");
        if (loadout.Pawns.Distinct().Count() != loadout.Pawns.Count)
            return new Error(ErrorCode.LoadoutDuplicatePawn);
        if (loadout.Pawns.Any(p => !owned.Pawns.Contains(p)))
            return new Error(ErrorCode.PawnNotOwned);
        if (loadout.Commander is { } commander && !owned.Commanders.Contains(commander))
            return new Error(ErrorCode.CommanderNotOwned);
        return null;
    }
}
