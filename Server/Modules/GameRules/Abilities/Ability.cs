using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;

namespace Runepawn.Server.GameRules.Abilities;

/// <summary>An ability put together from parts: at most one that the player activates, and any number of passive ones.</summary>
internal sealed record Ability
{
    public Ability(AbilityId id, AbilityKind kind, ActivePart? active, IReadOnlyList<PassivePart> passives)
    {
        if (kind is AbilityKind.Passive or AbilityKind.Home != (active is null))
            throw new ArgumentException($"Ability {id} cannot be {kind}: {(active is null ? "there is nothing to activate" : "it is activated by the player")}.");
        (Id, Kind, Active, Passives) = (id, kind, active, passives);
    }

    public AbilityId Id { get; }
    public AbilityKind Kind { get; }
    public ActivePart? Active { get; }
    public IReadOnlyList<PassivePart> Passives { get; }

    /// <summary>It needs the whole turn: it takes the place of the roll, or it works from this turn on.</summary>
    public bool IsOnlyBeforeRoll { get => Kind == AbilityKind.ActiveTurn || field; init; }
}
