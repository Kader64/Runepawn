using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules;

/// <summary>
/// Kinds and numbers of the abilities from <c>Shared/Balance/characters.json</c>. The limits of use come with the
/// loadout definitions instead, because they are part of the match state.
/// </summary>
internal sealed class GameBalance
{
    private const string FileName = "characters.json";

    private readonly Dictionary<AbilityId, AbilityEntry> _abilities;

    private GameBalance(BalanceFile file) => _abilities = file.Pawns.ToDictionary(pawn => pawn.Ability.Id, pawn => pawn.Ability);

    public static GameBalance Load()
    {
        using var stream = typeof(GameBalance).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    public static GameBalance Parse(string json)
    {
        var options = new JsonSerializerOptions { TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver() };
        ContractsJson.Configure(options);
        return new GameBalance(JsonSerializer.Deserialize<BalanceFile>(json, options)!);
    }

    public AbilityKind KindOf(AbilityId ability) => Entry(ability).Kind;

    public int Value(AbilityId ability, string name) =>
        Entry(ability).Values?.TryGetValue(name, out var value) == true
            ? value
            : throw new InvalidDataException($"{FileName}: ability {ability} needs the value {name}.");

    private AbilityEntry Entry(AbilityId ability) =>
        _abilities.TryGetValue(ability, out var entry) ? entry : throw new InvalidDataException($"{FileName}: ability {ability} is missing.");

    private sealed record BalanceFile(IReadOnlyList<PawnEntry> Pawns);
    private sealed record PawnEntry(PawnTypeId Id, AbilityEntry Ability);
    private sealed record AbilityEntry(AbilityId Id, AbilityKind Kind, IReadOnlyDictionary<string, int>? Values = null);
}
