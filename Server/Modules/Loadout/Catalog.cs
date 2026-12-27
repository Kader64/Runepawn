using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Loadout;

/// <summary>What every new player receives.</summary>
internal sealed record StarterContent(
    IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders, PlayerLoadout Loadout);

/// <summary>All pawns and commanders in the game, read from <c>Shared/Balance/characters.json</c>.</summary>
internal sealed partial record Catalog(
    IReadOnlyList<PawnDefinition> Pawns, IReadOnlyList<CommanderDefinition> Commanders, IReadOnlyList<PawnSetDefinition> Sets, StarterContent Starter)
{
    public const string FileName = "characters.json";

    public static Catalog Load()
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Throws when the data contradicts itself, so that a mistake stops the server at the start and not a match.</summary>
    public static Catalog Parse(string json)
    {
        // This module reads the whole file, so it is the one that rejects misspelled names of fields.
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        ContractsJson.Configure(options);
        CharactersFile file;
        try
        {
            file = JsonSerializer.Deserialize<CharactersFile>(json, options) ?? throw Invalid("it is empty");
        }
        catch (JsonException exception)
        {
            throw Invalid(exception.Message);
        }
        var catalog = new Catalog([.. file.Pawns.Select(Define)], [.. file.Commanders.Select(Define)], [.. file.Sets.Select(Define)], file.Starter);

        if (FindDuplicate(catalog.Pawns.Select(p => p.Id)) is { } pawn) throw Invalid($"pawn {pawn} is repeated");
        if (FindDuplicate(catalog.Pawns.Select(p => p.Ability.Id)) is { } ability) throw Invalid($"ability {ability} is repeated");
        if (FindDuplicate(catalog.Commanders.Select(c => c.Id)) is { } commander) throw Invalid($"commander {commander} is repeated");

        var limits = catalog.Pawns.SelectMany(p => p.Ability.CooldownTurns?.Values.Cast<int?>().Append(p.Ability.Uses) ?? [p.Ability.Uses])
            .Concat(catalog.Commanders.SelectMany(c => new[] { c.Uses, c.CooldownTurns }));
        if (limits.Any(limit => limit <= 0)) throw Invalid("uses and cooldowns must be positive, or left out when there is no limit");

        if (FindDuplicate(catalog.Sets.Select(s => s.Id)) is { } set) throw Invalid($"set {set} is repeated");
        var inSets = catalog.Sets.SelectMany(s => s.Pawns).ToList();
        if (FindDuplicate(inSets) is { } shared) throw Invalid($"pawn {shared} is in two sets");
        if (!catalog.Pawns.Select(p => p.Id).ToHashSet().SetEquals(inSets)) throw Invalid("every pawn must be in a set, and every pawn of a set must exist");
        if (catalog.Sets.Any(s => s.Pawns.Count + s.ComingNameKeys.Count > PawnSetDefinition.Size))
            throw Invalid($"a set has more than {PawnSetDefinition.Size} pawns");
        if (file.Sets.SelectMany(s => s.Coming ?? []).Any(coming => inSets.Contains(coming.Id))) throw Invalid("a pawn that is coming is already in the game");
        if (catalog.Sets.Any(s => !HexColor().IsMatch(s.Color))) throw Invalid("the color of a set must look like #3f86f5");

        // Items missing from the catalog are not counted as owned, so this also finds unknown starter items.
        var owned = catalog.OwnedItems(catalog.Starter.Pawns, catalog.Starter.Commanders);
        if (owned.Pawns.Count != catalog.Starter.Pawns.Count || owned.Commanders.Count != catalog.Starter.Commanders.Count)
            throw Invalid("a starter item is unknown or repeated");
        if (LoadoutRules.ValidateForMatch(catalog.Starter.Loadout, owned) is { } error)
            throw Invalid($"the starter loadout is not allowed: {error.Code}");

        return catalog;
    }

    /// <summary>The given items in catalog order, without those that are no longer in the catalog.</summary>
    public OwnedItems OwnedItems(IReadOnlyCollection<PawnTypeId> pawns, IReadOnlyCollection<CommanderId> commanders) => new(
        [.. Pawns.Select(p => p.Id).Where(pawns.Contains)],
        [.. Commanders.Select(c => c.Id).Where(commanders.Contains)]);

    private static PawnDefinition Define(PawnEntry pawn)
    {
        var ability = pawn.Ability;
        return new PawnDefinition(pawn.Id, $"pawn.{pawn.Id}.name", new AbilityDefinition(
            ability.Id, $"ability.{ability.Id}.name", $"ability.{ability.Id}.description", ability.Kind, ability.UsesPerLife, CooldownOf(ability)));
    }

    /// <summary>The file has one number, or an object with one for each number of players.</summary>
    private static Dictionary<int, int>? CooldownOf(AbilityEntry ability)
    {
        var players = Enumerable.Range(Board.MinPlayers, Board.MaxPlayers - Board.MinPlayers + 1);
        try
        {
            switch (ability.CooldownTurns)
            {
                case null: return null;
                case { ValueKind: JsonValueKind.Number } same: return players.ToDictionary(count => count, _ => same.GetInt32());
                case { ValueKind: JsonValueKind.Object } each:
                    var turns = each.EnumerateObject().ToDictionary(entry => int.Parse(entry.Name, CultureInfo.InvariantCulture), entry => entry.Value.GetInt32());
                    if (turns.Keys.Order().SequenceEqual(players)) return turns;
                    break;
            }
        }
        catch (Exception exception) when (exception is FormatException or InvalidOperationException or ArgumentException)
        {
        }
        throw Invalid($"the cooldown of {ability.Id} must be a whole number, or one for each of {string.Join(", ", players)} players");
    }

    private static CommanderDefinition Define(CommanderEntry commander) => new(
        commander.Id, $"commander.{commander.Id}.name", $"commander.{commander.Id}.description", commander.UsesPerMatch, commander.CooldownTurns);

    private static PawnSetDefinition Define(SetEntry set) => new(
        set.Id, $"set.{set.Id}.name", set.Color, set.Pawns, [.. (set.Coming ?? []).Select(pawn => $"pawn.{pawn.Id}.name")]);

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex HexColor();

    private static T? FindDuplicate<T>(IEnumerable<T> ids) where T : struct =>
        ids.GroupBy(id => id).FirstOrDefault(g => g.Count() > 1)?.Key;

    private static InvalidDataException Invalid(string reason) => new($"{FileName} is invalid: {reason}.");

    // The file. The client translates the texts and GameRules reads the values, so they are only checked for their shape here.
    private sealed record CharactersFile(
        IReadOnlyList<PawnEntry> Pawns, IReadOnlyList<CommanderEntry> Commanders, IReadOnlyList<SetEntry> Sets, IReadOnlyDictionary<string, Texts> Words,
        RulesEntry Rules, EffectsEntry Effects, StarterContent Starter);

    private sealed record RulesEntry(
        int SureSixAfterTurns, int? TurnLimitFor2Players = null, int? TurnLimitForMorePlayers = null);

    private sealed record EffectsEntry(int SpeedSteps, int SlowSteps);

    private sealed record PawnEntry(PawnTypeId Id, Texts Name, AbilityEntry Ability);

    private sealed record AbilityEntry(
        AbilityId Id, AbilityKind Kind, Texts Name, Texts Description,
        int? UsesPerLife = null, JsonElement? CooldownTurns = null, IReadOnlyDictionary<string, JsonElement>? Values = null);

    private sealed record CommanderEntry(
        CommanderId Id, Texts Name, Texts Description, AbilityKind? Kind = null,
        int? UsesPerMatch = null, int? CooldownTurns = null, IReadOnlyDictionary<string, JsonElement>? Values = null);

    /// <param name="Coming">Pawns that are announced but not in the game yet.</param>
    private sealed record SetEntry(
        PawnSetId Id, Texts Name, string Color, IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<ComingEntry>? Coming = null);

    private sealed record ComingEntry(PawnTypeId Id, Texts Name);

    private sealed record Texts(string En, string Pl);
}
