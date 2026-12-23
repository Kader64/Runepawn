using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Abilities.Passive;
using Runepawn.Server.GameRules.BoardObjects;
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
        var general = new Commander(Contracts.Common.Commanders.Oracle) { Passives = [new ExtraSteps(1, (_, _) => true)] };
        var game = new Scenario(rules: With(general));
        game.OnTrack(game.Mine(Trapper), 5).WithRerolls(1).Roll(3);

        Assert.False(game.Can(new RerollDice()));
        game.Move(game.Mine(Trapper)).AssertOnTrack(game.Mine(Trapper), 9);
    }

    [Fact]
    public void Commander_can_order_a_pawn_to_use_any_active_part()
    {
        var game = Order(AbilityKind.Active, new ActivePart(Targets.EnemiesOnTrack, new ApplyStatus(StatusEffects.Poison, 3)));
        var (trapper, enemy) = (game.Mine(Trapper), game.Theirs(Wizard));
        game.OnTrack(trapper, 5).OnTrack(enemy, 40).WithRerolls(1);

        game.Do(new UseCommander(trapper, enemy));

        Assert.Equal(new CommanderUsed(0, Contracts.Common.Commanders.Oracle, trapper, enemy), game.Events[0]);
        Assert.Equal(new StatusEffect(StatusEffects.Poison, 3, trapper), game.Single<EffectApplied>().Effect);
        Assert.Equal((0, 0, 3), (game.State.ActiveSeat, game.State.Seats[0].CommanderUsesLeft, game[trapper].AbilityUsesLeft));
        Assert.DoesNotContain(game.Legal, legal => legal.Action is UseCommander);
    }

    [Fact]
    public void Order_that_uses_the_turn_ends_it_and_is_not_given_after_the_roll()
    {
        var game = Order(AbilityKind.ActiveTurn, new ActivePart(Targets.AlliesOnTrack, new SwapPlaces()));
        var (trapper, poisoner) = (game.Mine(Trapper), game.Mine(Poisoner));
        game.OnTrack(trapper, 5).OnTrack(poisoner, 20).WithRerolls(2);
        var order = new UseCommander(trapper, poisoner);
        Assert.Equal(new PawnLocation(PawnZone.Track, 20), game.Preview(order).Destination);

        game.Do(order).AssertOnTrack(trapper, 20);

        Assert.Equal(1, game.State.ActiveSeat);
        game.PassTurn().Roll(1);
        Assert.False(game.Can(order));
    }

    [Fact]
    public void Pawn_in_the_start_base_or_stunned_takes_no_orders()
    {
        var game = Order(AbilityKind.Active, new ActivePart(Targets.EnemiesOnTrack, new ApplyStatus(StatusEffects.Poison, 3)));
        var (trapper, enemy) = (game.Mine(Trapper), game.Theirs(Wizard));
        game.OnTrack(trapper, 5).OnTrack(enemy, 40).WithRerolls(1)
            .Set(game[trapper] with { Effects = [new StatusEffect(StatusEffects.Stunned, 1, trapper)] });

        Assert.DoesNotContain(game.Legal, legal => legal.Action is UseCommander);
    }

    [Fact]
    public void Hidden_order_stays_secret_and_its_trap_works()
    {
        var game = Order(AbilityKind.Active, new ActivePart(Targets.None, new LayTrap()));
        var (wizard, enemy) = (game.Mine(Wizard), game.Theirs(Wizard));
        game.OnTrack(wizard, 32).OnTrack(enemy, 30).WithRerolls(1);

        game.Do(new UseCommander(wizard, null));

        Assert.All(game.Emitted.Where(e => e.Event is CommanderUsed or TrapPlaced), e => Assert.Equal(0, e.OnlyVisibleToSeat));
        var rules = new GameRulesEngine(With(new Commander(Contracts.Common.Commanders.Oracle)
            { Order = new(AbilityKind.Active, new ActivePart(Targets.None, new LayTrap())) }));
        Assert.Null(rules.GetView(game.State, 1).Seats[0].CommanderUsesLeft);
        Assert.Equal(0, rules.GetView(game.State, 0).Seats[0].CommanderUsesLeft);

        game.TurnOf(1).Roll(2).Move(enemy).AssertInBase(enemy);
        // The Wizard spent the commander's use, so the trap does not give it one of its own.
        Assert.Equal(2, game[wizard].AbilityUsesLeft);
    }

    [Fact]
    public void Order_cannot_be_passive() =>
        Assert.Throws<ArgumentException>(() => new CommanderOrder(AbilityKind.Passive, new ActivePart(Targets.None, new LayTrap())));

    [Fact]
    public void New_kind_of_board_object_needs_no_change_in_the_engine()
    {
        var game = new Scenario(rules: Scenario.Rulebook with { Objects = [new Quicksand(8)] });
        var poisoner = game.Mine(Poisoner);
        game.OnTrack(poisoner, 5).Roll(3).Move(poisoner);

        Assert.Equal(StatusEffects.Stunned, game.Single<EffectApplied>().Effect.Id);
    }

    /// <summary>Stuns every pawn that stops on its tile.</summary>
    private sealed class Quicksand(int tile) : BoardObject
    {
        public override bool OnPawnEntered(Play play, PawnState pawn)
        {
            if (pawn.Location.Index == tile) play.AddEffect(pawn.Pawn, new StatusEffect(StatusEffects.Stunned, 2, pawn.Pawn));
            return false;
        }
    }

    private static Scenario Order(AbilityKind kind, ActivePart part) =>
        new(rules: With(new Commander(Contracts.Common.Commanders.Oracle) { Order = new(kind, part) }));

    private static Rulebook With(Commander commander) => Scenario.Rulebook with
    {
        Commanders = new Dictionary<CommanderId, Commander> { [commander.Id] = commander },
    };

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
