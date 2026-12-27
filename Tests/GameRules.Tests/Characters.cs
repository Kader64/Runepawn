using System.Globalization;
using System.Text.Json.Nodes;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules.Tests;

/// <summary>Characters read from the balance file: their rules, and their definitions as the Loadout module would give them.</summary>
internal sealed class Characters
{
    private readonly Dictionary<PawnTypeId, PawnDefinition> _pawns;

    private Characters(string json)
    {
        Json = json;
        Balance = GameBalance.Parse(json);
        Rulebook = Rulebook.Create(Balance);
        _pawns = JsonNode.Parse(json)!["pawns"]!.AsArray().Select(pawn => Define(pawn!)).ToDictionary(pawn => pawn.Id);
    }

    /// <summary>The characters of the game, with the numbers of today.</summary>
    public static Characters Real { get; } = new(ReadFile());

    /// <summary>
    /// The same characters with the numbers that the tests were written for, so that a change of the balance breaks no test.
    /// </summary>
    public static Characters Pinned { get; } = new(Pin(ReadFile()));

    public static CommanderDefinition Oracle { get; } = new(Commanders.Oracle, "", "", 1);
    public static CommanderDefinition Herald { get; } = new(Commanders.Herald, "", "", null);

    public string Json { get; }
    public GameBalance Balance { get; }
    public Rulebook Rulebook { get; }
    public IReadOnlyCollection<PawnTypeId> Pawns => _pawns.Keys;

    public PawnDefinition Pawn(PawnTypeId type) => _pawns[type];

    public MatchLoadout Loadout(params IEnumerable<PawnTypeId> pawns) => Loadout(Oracle, pawns);

    public MatchLoadout Loadout(CommanderDefinition commander, IEnumerable<PawnTypeId> pawns) => new([.. pawns.Select(Pawn)], commander);

    private static PawnDefinition Define(JsonNode pawn)
    {
        var ability = pawn["ability"]!;
        return new PawnDefinition(new PawnTypeId((string)pawn["id"]!), "", new AbilityDefinition(
            new AbilityId((string)ability["id"]!), "", "", Enum.Parse<AbilityKind>((string)ability["kind"]!),
            (int?)ability["usesPerLife"], Cooldown(ability["cooldownTurns"])));
    }

    private static Dictionary<int, int>? Cooldown(JsonNode? turns) => turns switch
    {
        null => null,
        JsonObject each => each.ToDictionary(entry => int.Parse(entry.Key, CultureInfo.InvariantCulture), entry => (int)entry.Value!),
        _ => new() { [2] = (int)turns, [3] = (int)turns, [4] = (int)turns },
    };

    private static string Pin(string json)
    {
        var file = JsonNode.Parse(json)!;
        Limit(Contracts.Common.Abilities.Teleport, uses: 2);
        Limit(Contracts.Common.Abilities.ToxicShot, uses: 1);
        Limit(Contracts.Common.Abilities.PlaceTrap, uses: 3);
        Limit(Contracts.Common.Abilities.Backstab, uses: 1);
        Limit(Contracts.Common.Abilities.Charge, uses: 1);
        Value(Contracts.Common.Abilities.Scent, "bonusSteps", 1);
        Value(Contracts.Common.Abilities.ToxicShot, "poisonTurns", 6);
        Value(Contracts.Common.Abilities.Backstab, "sightRange", 3);
        Value(Contracts.Common.Abilities.Backstab, "slowMoves", 1);
        Value(Contracts.Common.Abilities.EternalFlame, "fireTurnsFor2Players", 3);
        Value(Contracts.Common.Abilities.EternalFlame, "fireTurnsFor4Players", 2);
        Value(Contracts.Common.Abilities.SoulHarvest, "soulsFor2Players", 3);
        Value(Contracts.Common.Abilities.Charge, "stunTurns", 1);
        Value(Contracts.Common.Abilities.Starvation, "captures", "half");
        Value(Contracts.Common.Abilities.CallOfTheSea, "range", 5);
        Value(Contracts.Common.Abilities.CallOfTheSea, "pullSteps", 1);
        Value(Contracts.Common.Abilities.CallOfTheSea, "slowMoves", 1);
        Limit(Contracts.Common.Abilities.Rage, uses: 1);
        Value(Contracts.Common.Abilities.Rage, "extraRolls", 3);
        Value(Contracts.Common.Abilities.Rage, "bleedingTurns", 3);
        Ready(Contracts.Common.Abilities.Snowball, turns: 3);
        Value(Contracts.Common.Abilities.Snowball, "stunTurns", 1);
        Value(Contracts.Common.Abilities.Rebirth, "chance", 25);
        Value(Contracts.Common.Abilities.Rebirth, "chancePerStack", 25);
        Ready(Contracts.Common.Abilities.Brew, turns: 3);
        Value(Contracts.Common.Abilities.Brew, "shieldTurns", 1);
        Limit(Contracts.Common.Abilities.TurnBackTime, uses: 1);
        Ready(Contracts.Common.Abilities.RuneOfProtection, turns: 7);
        Value(Contracts.Common.Abilities.RuneOfProtection, "shieldTurns", 2);
        Ready(Contracts.Common.Abilities.Cannonball, turns: 3);
        Value(Contracts.Common.Abilities.Cannonball, "sightRange", 6);
        Value(Contracts.Common.Abilities.Cannonball, "pushSteps", 2);
        Value(Contracts.Common.Abilities.Cannonball, "stunTurns", 1);
        Limit(Contracts.Common.Abilities.GrapplingHook, uses: 2);
        Value(Contracts.Common.Abilities.GrapplingHook, "range", 5);
        Limit(Contracts.Common.Abilities.ForwardOrder, uses: 2);
        Value(Contracts.Common.Abilities.ForwardOrder, "speedPower", 3);
        Value(Contracts.Common.Abilities.ForwardOrder, "speedMoves", 1);
        file["effects"]!["speedSteps"] = 2;
        file["effects"]!["slowSteps"] = 1;
        file["rules"]!["sureSixAfterTurns"] = 3;
        file["rules"]!["turnLimitFor2Players"] = 60;
        file["rules"]!["turnLimitForMorePlayers"] = 75;
        file["commanders"]!.AsArray().Single(commander => (string)commander!["id"]! == "herald")!["values"]!["sureSixAfterTurns"] = 0;
        return file.ToJsonString();

        JsonObject Ability(AbilityId id) =>
            file["pawns"]!.AsArray().Select(pawn => pawn!["ability"]!.AsObject()).Single(ability => (string)ability["id"]! == id.Value);

        void Limit(AbilityId id, int uses)
        {
            var ability = Ability(id);
            ability["usesPerLife"] = uses;
            ability.Remove("cooldownTurns");
        }

        void Ready(AbilityId id, int turns)
        {
            var ability = Ability(id);
            ability["cooldownTurns"] = turns;
            ability.Remove("usesPerLife");
        }

        void Value(AbilityId id, string name, JsonNode value) => Ability(id)["values"]![name] = value;
    }

    private static string ReadFile()
    {
        using var reader = new StreamReader(typeof(GameBalance).Assembly.GetManifestResourceStream("characters.json")!);
        return reader.ReadToEnd();
    }
}
