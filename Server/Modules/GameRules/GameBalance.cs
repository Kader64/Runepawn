using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.GameRules;

/// <summary>
/// Kinds and numbers of abilities and commanders from <c>Shared/Balance/characters.json</c>. The limits of use come with the
/// loadout definitions instead, because they are part of the match state.
/// </summary>
internal sealed class GameBalance
{
    private const string FileName = "characters.json";

    private readonly Dictionary<AbilityId, BalanceEntry> _abilities;
    private readonly Dictionary<CommanderId, BalanceEntry> _commanders;

    private GameBalance(BalanceFile file)
    {
        _abilities = file.Pawns.ToDictionary(pawn => new AbilityId(pawn.Ability.Id), pawn => pawn.Ability);
        _commanders = file.Commanders.ToDictionary(commander => new CommanderId(commander.Id));
        Rules = file.Rules;
        if (Rules is { TurnLimitFor2Players: < 1 } or { TurnLimitForMorePlayers: < 1 })
            throw new InvalidDataException($"{FileName}: a turn limit must be above zero.");
        Effects = file.Effects;
        if (Effects is { SpeedSteps: < 1 } or { SlowSteps: < 1 })
            throw new InvalidDataException($"{FileName}: speed and slowness must change a move by at least 1.");
    }

    public RulesEntry Rules { get; }
    public EffectsEntry Effects { get; }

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

    public BalanceEntry Of(AbilityId ability) =>
        _abilities.TryGetValue(ability, out var entry) ? entry : throw new InvalidDataException($"{FileName}: ability {ability} is missing.");

    public BalanceEntry Of(CommanderId commander) =>
        _commanders.TryGetValue(commander, out var entry) ? entry : throw new InvalidDataException($"{FileName}: commander {commander} is missing.");

    private sealed record BalanceFile(IReadOnlyList<PawnEntry> Pawns, IReadOnlyList<BalanceEntry> Commanders, RulesEntry Rules, EffectsEntry Effects);
    private sealed record PawnEntry(BalanceEntry Ability);
}

/// <summary>Settings of the game that belong to no character.</summary>
/// <param name="TurnLimitFor2Players">Turns of each player after which the match ends. <c>null</c> when there is no limit.</param>
/// <param name="TurnLimitForMorePlayers">The same with 3 or 4 players.</param>
internal sealed record RulesEntry(int SureSixAfterTurns, int? TurnLimitFor2Players = null, int? TurnLimitForMorePlayers = null)
{
    public RulesEntry WithoutTurnLimit() => this with { TurnLimitFor2Players = null, TurnLimitForMorePlayers = null };

    public int? LastRound(int players) => players == 2 ? TurnLimitFor2Players : TurnLimitForMorePlayers;
}

/// <summary>Numbers of the effects that are the same for every character that gives them.</summary>
internal sealed record EffectsEntry(int SpeedSteps, int SlowSteps);

/// <summary>Settings of one ability or commander.</summary>
/// <param name="Kind">For a commander only when it gives orders.</param>
internal sealed record BalanceEntry(string Id, AbilityKind Kind = AbilityKind.Passive, IReadOnlyDictionary<string, JsonElement>? Values = null)
{
    public int Value(string name) =>
        Find(name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out var number)
            ? number
            : throw Missing(name, "a whole number");

    /// <summary>One number for each number of players, e.g. <c>soulsFor2Players</c>. They have separate names, so that a description can show them.</summary>
    public IReadOnlyDictionary<int, int> ByPlayers(string name) => Enumerable.Range(Board.MinPlayers, Board.MaxPlayers - Board.MinPlayers + 1)
        .ToDictionary(players => players, players => Value($"{name}For{players}Players"));

    public Amount Amount(string name) =>
        (Find(name) is { } value ? GameRules.Amount.Parse(value) : null) ?? throw Missing(name, "a number above zero, \"half\" or \"all\"");

    private JsonElement? Find(string name) => Values?.TryGetValue(name, out var value) == true ? value : null;

    private InvalidDataException Missing(string name, string expected) =>
        new($"characters.json: the value {name} of {Id} must be {expected}.");
}
