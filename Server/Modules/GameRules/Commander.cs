using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;

namespace Runepawn.Server.GameRules;

/// <summary>A commander put together from parts, like an <see cref="Abilities.Ability"/>. The limits of use come from the loadout definition.</summary>
internal sealed record Commander(CommanderId Id)
{
    /// <summary>The player may repeat a roll.</summary>
    public bool CanReroll { get; init; }

    /// <summary>Replaces the number of turns after which every player gets a guaranteed 6. <c>null</c> changes nothing.</summary>
    public int? SureSixAfterTurns { get; init; }

    /// <summary>What the player can order one of their pawns to do.</summary>
    public CommanderOrder? Order { get; init; }

    /// <summary>Work for every pawn of the player, next to the pawn's own ability.</summary>
    public IReadOnlyList<PassivePart> Passives { get; init; } = [];
}

/// <param name="Kind">When the order can be given and whether it uses the turn, as for the abilities of pawns.</param>
/// <param name="Part">The same parts as those of pawns. The ordered pawn is the one that uses it.</param>
internal sealed record CommanderOrder(AbilityKind Kind, ActivePart Part)
{
    public AbilityKind Kind { get; } = Kind is AbilityKind.Active or AbilityKind.ActiveTurn
        ? Kind
        : throw new ArgumentException("An order is given by the player, so it cannot be passive.", nameof(Kind));
}
