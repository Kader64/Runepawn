using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;
using Xunit;
using static Runepawn.Contracts.Common.PawnTypes;

namespace Runepawn.Server.GameRules.Tests;

public sealed class RulebookTests
{
    private static readonly string Json = ReadFile();

    [Fact]
    public void Rulebook_and_the_balance_file_have_the_same_characters()
    {
        using var file = JsonDocument.Parse(Json);
        var pawns = file.RootElement.GetProperty("pawns").EnumerateArray()
            .Select(pawn => (Id(pawn), Id(pawn.GetProperty("ability"))));
        var commanders = file.RootElement.GetProperty("commanders").EnumerateArray().Select(Id);

        Assert.Equal(pawns.Order(), Scenario.Rulebook.Abilities.Select(entry => (entry.Key.Value, entry.Value.Id.Value)).Order());
        Assert.Equal(commanders.Order(), Scenario.Rulebook.Commanders.Keys.Select(id => id.Value).Order());

        static string Id(JsonElement item) => item.GetProperty("id").GetString()!;
    }

    [Fact]
    public void Numbers_come_from_the_file()
    {
        var game = new Scenario(rules: Changed("\"poisonTurns\": 6", "\"poisonTurns\": 2"));
        var (poisoner, enemy) = (game.Mine(Poisoner), game.Theirs(Wizard));
        game.OnTrack(poisoner, 5).OnTrack(enemy, 40).Use(poisoner, enemy);

        Assert.Equal(2, game.Single<EffectApplied>().Effect.TurnsLeft);
    }

    [Fact]
    public void Missing_number_stops_the_start() =>
        Assert.Throws<InvalidDataException>(() => Changed("\"poisonTurns\": 6", "\"poisonTurn\": 6"));

    [Fact]
    public void Ability_without_an_active_part_must_be_passive() =>
        Assert.Throws<ArgumentException>(() => Changed("\"kind\": \"Passive\"", "\"kind\": \"Active\""));

    [Fact]
    public void One_ability_can_join_active_and_passive_parts()
    {
        var wizard = new Ability(Contracts.Common.Abilities.Teleport, AbilityKind.ActiveTurn,
            new ActivePart(Targets.AlliesOnTrack, new SwapPlaces()), [new ExtraSteps(2, (_, _) => true)]);
        var game = new Scenario(rules: Scenario.Rulebook with
        {
            Abilities = new Dictionary<PawnTypeId, Ability>(Scenario.Rulebook.Abilities) { [Wizard] = wizard },
        });
        var pawn = game.Mine(Wizard);
        game.OnTrack(pawn, 5).OnTrack(game.Mine(Poisoner), 20);

        Assert.True(game.Can(new UseAbility(pawn, game.Mine(Poisoner))));
        game.Roll(3).Move(pawn).AssertOnTrack(pawn, 10);
    }

    [Fact]
    public void Commander_can_give_a_passive_part_to_every_pawn()
    {
        var general = new Commander(Contracts.Common.Commanders.Oracle, CanReroll: false, [new ExtraSteps(1, (_, _) => true)]);
        var game = new Scenario(rules: Scenario.Rulebook with
        {
            Commanders = new Dictionary<CommanderId, Commander> { [general.Id] = general },
        });
        game.OnTrack(game.Mine(Trapper), 5).WithRerolls(1).Roll(3);

        Assert.False(game.Can(new RerollDice()));
        game.Move(game.Mine(Trapper)).AssertOnTrack(game.Mine(Trapper), 9);
    }

    internal static Rulebook Changed(string from, string to)
    {
        Assert.Contains(from, Json);
        return Rulebook.Create(GameBalance.Parse(Json.Replace(from, to)));
    }

    private static string ReadFile()
    {
        using var reader = new StreamReader(typeof(GameBalance).Assembly.GetManifestResourceStream("characters.json")!);
        return reader.ReadToEnd();
    }
}
