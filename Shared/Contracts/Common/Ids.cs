using System.Text.Json.Serialization;
using Runepawn.Contracts.Json;

namespace Runepawn.Contracts.Common;

/// <summary>Identyfikator konta gracza. W JWT jest to claim <c>sub</c>.</summary>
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

/// <summary>Rodzaj pionka, np. <c>wolf</c>. Znane wartości: <see cref="PawnTypes"/>.</summary>
[JsonConverter(typeof(PawnTypeIdConverter))]
public readonly record struct PawnTypeId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Rodzaj umiejętności. Znane wartości: <see cref="Abilities"/>.</summary>
[JsonConverter(typeof(AbilityIdConverter))]
public readonly record struct AbilityId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Rodzaj dowódcy. Znane wartości: <see cref="Commanders"/>.</summary>
[JsonConverter(typeof(CommanderIdConverter))]
public readonly record struct CommanderId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>Efekt utrzymujący się na pionku. Znane wartości: <see cref="StatusEffects"/>.</summary>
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

    public static readonly IReadOnlyList<PawnTypeId> Mvp = [Wolf, Jester, Wizard, Poisoner, Trapper, Assassin];
}

public static class Abilities
{
    public static readonly AbilityId Scent = new("scent");
    public static readonly AbilityId FoolsImmunity = new("fools_immunity");
    public static readonly AbilityId Teleport = new("teleport");
    public static readonly AbilityId ToxicShot = new("toxic_shot");
    public static readonly AbilityId PlaceTrap = new("place_trap");
    public static readonly AbilityId Backstab = new("backstab");

    public static readonly IReadOnlyList<AbilityId> Mvp = [Scent, FoolsImmunity, Teleport, ToxicShot, PlaceTrap, Backstab];
}

public static class Commanders
{
    public static readonly CommanderId Oracle = new("oracle");

    public static readonly IReadOnlyList<CommanderId> Mvp = [Oracle];
}

public static class StatusEffects
{
    public static readonly StatusEffectId Poison = new("poison");
}
