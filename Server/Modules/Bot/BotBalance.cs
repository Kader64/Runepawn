using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>
/// The numbers of <c>Shared/Balance/characters.json</c> that the bot needs to judge a danger. <see cref="GameView"/> does not
/// contain them.
/// </summary>
/// <param name="PoisonTurns">Turns until poison captures a pawn.</param>
/// <param name="PullRange">How far a Siren reaches, in tiles.</param>
/// <param name="Souls">Souls of a full collection by the number of players in the match.</param>
/// <param name="StunTurns">Turns that a pawn loses after a charge that captures nobody.</param>
/// <param name="SnowballStunTurns">Turns that a pawn hit by a snowball loses.</param>
/// <param name="RageRolls">Moves of a Berserker that give an extra roll.</param>
/// <param name="BleedingTurns">Turns in which a Berserker has to reach home.</param>
/// <param name="RebirthChance">Chance that a captured Phoenix returns, from 0 to 1, by its stacks.</param>
/// <param name="RuneShieldTurns">Rounds that the shield from a Runemage lasts.</param>
/// <param name="BackstabSlowMoves">Moves of an enemy that an Assassin makes shorter.</param>
/// <param name="CannonPushSteps">Tiles that a cannonball sends an enemy back.</param>
/// <param name="CannonStunTurns">Turns that a pawn hit by a cannonball loses.</param>
/// <param name="OrderTiles">Tiles that a Captain adds to the next moves of a pawn, all together.</param>
/// <param name="StarvationCaptures">How many of the given number of pawns a Famine captures.</param>
internal sealed record BotBalance(
    int PoisonTurns, int PullRange, IReadOnlyDictionary<int, int> Souls, int StunTurns,
    int SnowballStunTurns, int RageRolls, int BleedingTurns, Func<int, double> RebirthChance, int RuneShieldTurns,
    int BackstabSlowMoves, int CannonPushSteps, int CannonStunTurns, int OrderTiles,
    Func<int, int> StarvationCaptures)
{
    private const string FileName = "characters.json";

    public static BotBalance Load()
    {
        using var stream = typeof(BotBalance).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    public static BotBalance Parse(string json)
    {
        using var file = JsonDocument.Parse(json);
        var abilities = file.RootElement.GetProperty("pawns").EnumerateArray()
            .Select(pawn => pawn.GetProperty("ability"))
            .ToDictionary(ability => new AbilityId(ability.GetProperty("id").GetString()!));

        return new BotBalance(
            Number(Abilities.ToxicShot, "poisonTurns"),
            Number(Abilities.CallOfTheSea, "range"),
            Enumerable.Range(Board.MinPlayers, Board.MaxPlayers - Board.MinPlayers + 1)
                .ToDictionary(players => players, players => Number(Abilities.SoulHarvest, $"soulsFor{players}Players")),
            Number(Abilities.Charge, "stunTurns"),
            Number(Abilities.Snowball, "stunTurns"),
            Number(Abilities.Rage, "extraRolls"),
            Number(Abilities.Rage, "bleedingTurns"),
            Rebirth(Number(Abilities.Rebirth, "chance"), Number(Abilities.Rebirth, "chancePerStack")),
            Number(Abilities.RuneOfProtection, "shieldTurns"),
            Number(Abilities.Backstab, "slowMoves"),
            Number(Abilities.Cannonball, "pushSteps"),
            Number(Abilities.Cannonball, "stunTurns"),
            Number(Abilities.ForwardOrder, "speedPower") * Number(Abilities.ForwardOrder, "speedMoves") * file.RootElement.GetProperty("effects").GetProperty("speedSteps").GetInt32(),
            Amount(Value(Abilities.Starvation, "captures")));

        JsonElement Value(AbilityId ability, string name) => abilities[ability].GetProperty("values").GetProperty(name);
        int Number(AbilityId ability, string name) => Value(ability, name).GetInt32();
    }

    private static Func<int, double> Rebirth(int chance, int perStack) => stacks => Math.Min(1, (chance + stacks * perStack) / 100.0);

    /// <summary>The words mean the same as in GameRules, which also rejects any other value at the start of the server.</summary>
    private static Func<int, int> Amount(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            var number = value.GetInt32();
            return total => Math.Min(number, total);
        }
        return value.GetString() == "all" ? total => total : total => (total + 1) / 2;
    }
}
