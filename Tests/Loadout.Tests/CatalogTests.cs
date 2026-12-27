using System.Text.Json.Nodes;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Xunit;

namespace Runepawn.Server.Loadout.Tests;

public sealed class CatalogTests
{
    [Fact]
    public void Catalog_has_every_character()
    {
        var catalog = Catalog.Load();

        Assert.Equal(PawnTypes.All, catalog.Pawns.Select(p => p.Id));
        Assert.Equal(Commanders.All, catalog.Commanders.Select(c => c.Id));
    }

    [Fact]
    public void Every_pawn_has_its_ability()
    {
        Assert.Equal(
            [
                (PawnTypes.Wolf, Abilities.Scent, AbilityKind.Passive),
                (PawnTypes.Jester, Abilities.FoolsImmunity, AbilityKind.Passive),
                (PawnTypes.Wizard, Abilities.Teleport, AbilityKind.ActiveTurn),
                (PawnTypes.Poisoner, Abilities.ToxicShot, AbilityKind.Active),
                (PawnTypes.Trapper, Abilities.PlaceTrap, AbilityKind.Active),
                (PawnTypes.Assassin, Abilities.Backstab, AbilityKind.Active),
                (PawnTypes.Inferno, Abilities.EternalFlame, AbilityKind.Passive),
                (PawnTypes.SoulCollector, Abilities.SoulHarvest, AbilityKind.Passive),
                (PawnTypes.Chivalry, Abilities.Charge, AbilityKind.ActiveTurn),
                (PawnTypes.Famine, Abilities.Starvation, AbilityKind.Home),
                (PawnTypes.Siren, Abilities.CallOfTheSea, AbilityKind.Passive),
                (PawnTypes.Berserker, Abilities.Rage, AbilityKind.Active),
                (PawnTypes.Snowman, Abilities.Snowball, AbilityKind.Active),
                (PawnTypes.Phoenix, Abilities.Rebirth, AbilityKind.Passive),
                (PawnTypes.Alchemist, Abilities.Brew, AbilityKind.Active),
                (PawnTypes.Shaman, Abilities.AncestralSpirits, AbilityKind.Passive),
                (PawnTypes.Chronomancer, Abilities.TurnBackTime, AbilityKind.Active),
                (PawnTypes.Runemage, Abilities.RuneOfProtection, AbilityKind.Active),
                (PawnTypes.Cannoneer, Abilities.Cannonball, AbilityKind.ActiveTurn),
                (PawnTypes.Boatswain, Abilities.GrapplingHook, AbilityKind.Active),
                (PawnTypes.Captain, Abilities.ForwardOrder, AbilityKind.Active),
            ],
            Catalog.Load().Pawns.Select(p => (p.Id, p.Ability.Id, p.Ability.Kind)));
    }

    [Fact]
    public void Text_keys_follow_one_pattern()
    {
        var catalog = Catalog.Load();

        Assert.All(catalog.Pawns, p => Assert.Equal(
            ($"pawn.{p.Id}.name", $"ability.{p.Ability.Id}.name", $"ability.{p.Ability.Id}.description"),
            (p.NameKey, p.Ability.NameKey, p.Ability.DescriptionKey)));
        Assert.All(catalog.Commanders, c => Assert.Equal(
            ($"commander.{c.Id}.name", $"commander.{c.Id}.description"), (c.NameKey, c.DescriptionKey)));
    }

    public static TheoryData<string, Action<JsonNode>> Mistakes => new()
    {
        { "repeated pawn", c => c["pawns"]![1]!["id"] = "wolf" },
        { "repeated commander", c => c["commanders"]!.AsArray().Add(c["commanders"]![0]!.DeepClone()) },
        { "repeated ability", c => c["pawns"]![1]!["ability"]!["id"] = "scent" },
        { "zero uses", c => c["pawns"]![2]!["ability"]!["usesPerLife"] = 0 },
        { "zero cooldown", c => c["pawns"]![2]!["ability"]!["cooldownTurns"] = 0 },
        { "misspelled field", c => c["pawns"]![2]!["ability"]!["usesPerLive"] = 2 },
        { "missing Polish name", c => c["pawns"]![0]!["name"]!.AsObject().Remove("pl") },
        { "pawn in two sets", c => c["sets"]![0]!["pawns"]![0] = "wolf" },
        { "pawn without a set", c => c["sets"]![0]!["pawns"]!.AsArray().RemoveAt(0) },
        { "unknown pawn in a set", c => c["sets"]![0]!["pawns"]![0] = "dragon" },
        { "set of five", c => c["sets"]![0]!["coming"] = JsonNode.Parse("""[{ "id": "x", "name": { "en": "X", "pl": "X" } }]""") },
        { "wrong color", c => c["sets"]![0]!["color"] = "green" },
        { "unknown starter pawn", c => c["starter"]!["pawns"]![0] = "dragon" },
        { "repeated starter commander", c => c["starter"]!["commanders"]!.AsArray().Add("oracle") },
        { "starter loadout with a pawn that is not granted", c => c["starter"]!["pawns"]!.AsArray().RemoveAt(0) },
        { "starter loadout with 3 pawns", c => c["starter"]!["loadout"]!["pawns"]!.AsArray().RemoveAt(0) },
    };

    [Theory]
    [MemberData(nameof(Mistakes), DisableDiscoveryEnumeration = true)]
    public void Contradictory_catalog_is_rejected(string mistake, Action<JsonNode> breakIt)
    {
        using var reader = new StreamReader(typeof(Catalog).Assembly.GetManifestResourceStream(Catalog.FileName)!);
        var json = JsonNode.Parse(reader.ReadToEnd())!;
        Catalog.Parse(json.ToJsonString());

        breakIt(json);

        Assert.True(Record.Exception(() => Catalog.Parse(json.ToJsonString())) is InvalidDataException, mistake);
    }
}
