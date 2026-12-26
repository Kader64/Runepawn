using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>A kind of abilities in the collection, by what limits their use. A new kind needs only a new line in <see cref="Kinds"/>.</summary>
/// <param name="Icon">A name from <see cref="UiNames"/>.</param>
internal sealed record AbilityFilter(string NameKey, string Icon, Func<AbilityDefinition, bool> Matches)
{
    public static readonly AbilityFilter All = new("loadout.filter.all", UiNames.IconAll, _ => true);

    public static readonly IReadOnlyList<AbilityFilter> Kinds =
    [
        new("loadout.filter.passive", UiNames.IconPassive, ability => ability.Kind == AbilityKind.Passive),
        new("loadout.filter.in_home", UiNames.IconInHome, ability => ability.Kind == AbilityKind.Home),
        new("loadout.filter.charges", UiNames.IconCharges, ability => ability.Uses is not null),
        new("loadout.filter.cooldown", UiNames.IconCooldown, ability => ability.CooldownTurns is not null),
    ];

    /// <summary>The first kind that fits, or <see cref="All"/> for an active ability without limits.</summary>
    public static AbilityFilter Of(AbilityDefinition ability) => Kinds.FirstOrDefault(kind => kind.Matches(ability)) ?? All;
}
