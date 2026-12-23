using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Loadout;

/// <summary>What every new player receives.</summary>
internal sealed record StarterContent(
    IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders, PlayerLoadout Loadout);

/// <summary>All pawns and commanders in the game, read from <c>catalog.json</c>.</summary>
internal sealed record Catalog(
    IReadOnlyList<PawnDefinition> Pawns, IReadOnlyList<CommanderDefinition> Commanders, StarterContent Starter)
{
    public static Catalog Load()
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream("catalog.json")!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Throws when the data contradicts itself, so that a mistake stops the server at the start and not a match.</summary>
    public static Catalog Parse(string json)
    {
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        ContractsJson.Configure(options);
        var catalog = JsonSerializer.Deserialize<Catalog>(json, options) ?? throw Invalid("it is empty");

        if (FindDuplicate(catalog.Pawns.Select(p => p.Id)) is { } pawn) throw Invalid($"pawn {pawn} is repeated");
        if (FindDuplicate(catalog.Commanders.Select(c => c.Id)) is { } commander) throw Invalid($"commander {commander} is repeated");

        var uses = catalog.Pawns.Select(p => p.Ability.Uses).Concat(catalog.Commanders.Select(c => c.Uses));
        if (uses.Any(u => u <= 0)) throw Invalid("uses must be positive, or null when unlimited");

        // Items missing from the catalog are not counted as owned, so this also finds unknown starter items.
        var owned = catalog.OwnedItems(catalog.Starter.Pawns, catalog.Starter.Commanders);
        if (owned.Pawns.Count != catalog.Starter.Pawns.Count || owned.Commanders.Count != catalog.Starter.Commanders.Count)
            throw Invalid("a starter item is unknown or repeated");
        if (LoadoutRules.Validate(catalog.Starter.Loadout, owned) is { } error)
            throw Invalid($"the starter loadout is not allowed: {error.Code}");

        return catalog;
    }

    /// <summary>The given items in catalog order, without those that are no longer in the catalog.</summary>
    public OwnedItems OwnedItems(IReadOnlyCollection<PawnTypeId> pawns, IReadOnlyCollection<CommanderId> commanders) => new(
        [.. Pawns.Select(p => p.Id).Where(pawns.Contains)],
        [.. Commanders.Select(c => c.Id).Where(commanders.Contains)]);

    private static T? FindDuplicate<T>(IEnumerable<T> ids) where T : struct =>
        ids.GroupBy(id => id).FirstOrDefault(g => g.Count() > 1)?.Key;

    private static InvalidDataException Invalid(string reason) => new($"catalog.json is invalid: {reason}.");
}
