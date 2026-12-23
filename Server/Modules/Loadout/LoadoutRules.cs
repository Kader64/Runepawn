using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Loadout;

internal sealed record OwnedItems(IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders);

internal static class LoadoutRules
{
    public const int PawnCount = 4;

    /// <summary>Returns the first broken rule, or <c>null</c> when the loadout is ready to play.</summary>
    public static Error? Validate(PlayerLoadout loadout, OwnedItems owned)
    {
        if (loadout.Pawns.Count > PawnCount)
            return new Error(ErrorCode.InvalidRequest, $"A loadout has {PawnCount} pawns, got {loadout.Pawns.Count}.");
        if (loadout.Pawns.Count < PawnCount)
            return new Error(ErrorCode.LoadoutIncomplete, $"A loadout has {PawnCount} pawns, got {loadout.Pawns.Count}.");
        if (string.IsNullOrEmpty(loadout.Commander.Value))
            return new Error(ErrorCode.LoadoutIncomplete, "The commander is missing.");
        if (loadout.Pawns.Distinct().Count() != PawnCount)
            return new Error(ErrorCode.LoadoutDuplicatePawn);
        if (loadout.Pawns.Any(p => !owned.Pawns.Contains(p)))
            return new Error(ErrorCode.PawnNotOwned);
        if (!owned.Commanders.Contains(loadout.Commander))
            return new Error(ErrorCode.CommanderNotOwned);
        return null;
    }
}
