using System.Text.Json.Serialization;
using Runepawn.Contracts.Json;

namespace Runepawn.Contracts.Common;

/// <summary>Player account id. Stored in the JWT as the <c>sub</c> claim.</summary>
[JsonConverter(typeof(PlayerIdConverter))]
public readonly record struct PlayerId(Guid Value)
{
    public static PlayerId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

[JsonConverter(typeof(MatchIdConverter))]
public readonly record struct MatchId(Guid Value)
{
    public static MatchId New() => new(Guid.CreateVersion7());
    public override string ToString() => Value.ToString();
}

/// <summary>Pawn type, e.g. <c>wolf</c>. Known values: <see cref="PawnTypes"/>.</summary>
[JsonConverter(typeof(PawnTypeIdConverter))]
public readonly record struct PawnTypeId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Themed set of pawns, e.g. <c>mages</c>. The sets are in the catalog.</summary>
[JsonConverter(typeof(PawnSetIdConverter))]
public readonly record struct PawnSetId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Ability type. Known values: <see cref="Abilities"/>.</summary>
[JsonConverter(typeof(AbilityIdConverter))]
public readonly record struct AbilityId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Commander type. Known values: <see cref="Commanders"/>.</summary>
[JsonConverter(typeof(CommanderIdConverter))]
public readonly record struct CommanderId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Effect that stays on a pawn. Known values: <see cref="StatusEffects"/>.</summary>
[JsonConverter(typeof(StatusEffectIdConverter))]
public readonly record struct StatusEffectId(string Value)
{
    public override string ToString() => Value;
}

public static class PawnTypes
{
    public static readonly PawnTypeId Wolf = new("wolf");
    public static readonly PawnTypeId Jester = new("jester");
    public static readonly PawnTypeId Wizard = new("wizard");
    public static readonly PawnTypeId Poisoner = new("poisoner");
    public static readonly PawnTypeId Trapper = new("trapper");
    public static readonly PawnTypeId Assassin = new("assassin");

    public static readonly PawnTypeId Inferno = new("inferno");
    public static readonly PawnTypeId SoulCollector = new("soul_collector");
    /// <summary>Shown to the player as Cavalry.</summary>
    public static readonly PawnTypeId Chivalry = new("chivalry");
    public static readonly PawnTypeId Famine = new("famine");
    public static readonly PawnTypeId Siren = new("siren");

    public static readonly PawnTypeId Berserker = new("berserker");
    public static readonly PawnTypeId Snowman = new("snowman");
    public static readonly PawnTypeId Phoenix = new("phoenix");
    public static readonly PawnTypeId Alchemist = new("alchemist");

    public static readonly PawnTypeId Shaman = new("shaman");
    public static readonly PawnTypeId Chronomancer = new("chronomancer");
    public static readonly PawnTypeId Runemage = new("runemage");

    public static readonly PawnTypeId Cannoneer = new("cannoneer");
    public static readonly PawnTypeId Boatswain = new("boatswain");
    public static readonly PawnTypeId Captain = new("captain");

    public static readonly IReadOnlyList<PawnTypeId> Mvp = [Wolf, Jester, Wizard, Poisoner, Trapper, Assassin];
    public static readonly IReadOnlyList<PawnTypeId> All = [.. Mvp, Inferno, SoulCollector, Chivalry, Famine, Siren, Berserker, Snowman, Phoenix, Alchemist, Shaman, Chronomancer, Runemage, Cannoneer, Boatswain, Captain];
}

public static class Abilities
{
    public static readonly AbilityId Scent = new("scent");
    public static readonly AbilityId FoolsImmunity = new("fools_immunity");
    public static readonly AbilityId Teleport = new("teleport");
    public static readonly AbilityId ToxicShot = new("toxic_shot");
    public static readonly AbilityId PlaceTrap = new("place_trap");
    public static readonly AbilityId Backstab = new("backstab");

    public static readonly AbilityId EternalFlame = new("eternal_flame");
    public static readonly AbilityId SoulHarvest = new("soul_harvest");
    public static readonly AbilityId Charge = new("charge");
    public static readonly AbilityId Starvation = new("starvation");
    public static readonly AbilityId CallOfTheSea = new("call_of_the_sea");

    public static readonly AbilityId Rage = new("rage");
    public static readonly AbilityId Snowball = new("snowball");
    public static readonly AbilityId Rebirth = new("rebirth");
    public static readonly AbilityId Brew = new("brew");

    public static readonly AbilityId AncestralSpirits = new("ancestral_spirits");
    public static readonly AbilityId TurnBackTime = new("turn_back_time");
    public static readonly AbilityId RuneOfProtection = new("rune_of_protection");

    public static readonly AbilityId Cannonball = new("cannonball");
    public static readonly AbilityId GrapplingHook = new("grappling_hook");
    public static readonly AbilityId ForwardOrder = new("forward_order");

    public static readonly IReadOnlyList<AbilityId> Mvp = [Scent, FoolsImmunity, Teleport, ToxicShot, PlaceTrap, Backstab];
    public static readonly IReadOnlyList<AbilityId> All = [.. Mvp, EternalFlame, SoulHarvest, Charge, Starvation, CallOfTheSea, Rage, Snowball, Rebirth, Brew, AncestralSpirits, TurnBackTime, RuneOfProtection, Cannonball, GrapplingHook, ForwardOrder];
}

public static class Commanders
{
    public static readonly CommanderId Oracle = new("oracle");

    /// <summary>Shown to the player as Herold in Polish.</summary>
    public static readonly CommanderId Herald = new("herald");

    public static readonly IReadOnlyList<CommanderId> Mvp = [Oracle];
    public static readonly IReadOnlyList<CommanderId> All = [.. Mvp, Herald];
}

/// <summary>Keywords shared by all characters. Their meaning and colors are in <c>Docs/effect-dictionary.md</c>.</summary>
public static class StatusEffects
{
    public static readonly StatusEffectId Poison = new("poison");
    /// <summary>The pawn cannot move or use its ability.</summary>
    public static readonly StatusEffectId Stunned = new("stunned");
    /// <summary>The pawn cannot be captured in any way.</summary>
    public static readonly StatusEffectId Shield = new("shield");
    /// <summary>The pawn is captured at the end, like by poison.</summary>
    public static readonly StatusEffectId Bleeding = new("bleeding");
    /// <summary>A move of the pawn gives it an extra roll.</summary>
    public static readonly StatusEffectId ExtraRoll = new("extra_roll");
    /// <summary>The next move is longer. Also a waiting effect of a player, see <c>SeatState.WaitingEffects</c>.</summary>
    public static readonly StatusEffectId Speed = new("speed");
    /// <summary>The next move is shorter.</summary>
    public static readonly StatusEffectId Slowed = new("slowed");
    /// <summary>The next moved pawn gets its ability back. Only as a waiting effect of a player.</summary>
    public static readonly StatusEffectId Renewal = new("renewal");

    public static readonly IReadOnlyList<StatusEffectId> All = [Poison, Stunned, Shield, Bleeding, ExtraRoll, Speed, Slowed, Renewal];
}
