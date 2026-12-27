using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.Bot;
using Runepawn.Server.GameRules;
using Xunit;
using Xunit.Abstractions;

namespace Runepawn.Server.Bot.Matches.Tests;

/// <summary>Plays whole matches on the real rules, so it is the only bot test that needs another module.</summary>
[Trait("Category", "Long")]
public sealed class BotAgainstRandomPlayerTests(ITestOutputHelper output)
{
    private const int Matches = 1_000;
    private const int MaxActions = 20_000;

    private static readonly PawnDefinition[] Pawns = ReadPawns();

    private readonly ServiceProvider _services =
        new ServiceCollection().AddBot().AddGameRules().BuildServiceProvider();

    /// <summary>One bot against random players. The required wins are so far above an equal share that luck does not reach them.</summary>
    [Theory]
    [InlineData(2, 600)]
    [InlineData(3, 450)]
    [InlineData(4, 360)]
    public void Bot_always_plays_legally_and_wins_more_often_than_random_players(int players, int requiredWins)
    {
        var wins = Enumerable.Range(0, Matches).AsParallel().Count(match => BotWins(match, players));

        output.WriteLine($"The bot won {wins} of {Matches} matches of {players} players.");
        Assert.True(wins >= requiredWins, $"The bot won only {wins} of {Matches} matches of {players} players.");
    }

    /// <summary>The bot changes seats every match, and the starting seat changes after each round, so neither has an advantage.</summary>
    private bool BotWins(int match, int players)
    {
        var rules = _services.GetRequiredService<IGameRules>();
        var bot = _services.GetRequiredService<IBotPlayer>();
        var random = new Random(match);
        var botSeat = match % players;

        var state = rules.CreateGame(new MatchSetup(
            [.. Enumerable.Range(0, players).Select(_ => RandomLoadout(random))], match / players % players)).State;
        for (var i = 0; i < MaxActions && state.Phase != TurnPhase.Finished; i++)
        {
            var legal = rules.GetLegalActions(state);
            var seat = state.ActiveSeat;
            var sensible = legal.Where(option => !IsHopeless(state, option.Action)).ToList();
            var action = seat == botSeat
                ? bot.ChooseAction(rules.GetView(state, seat), legal)
                : sensible[random.Next(sensible.Count)].Action;

            Assert.Contains(action, legal.Select(l => l.Action));
            int? dice = action is RollDice or RerollDice ? random.Next(1, 7) : null;
            var result = rules.Apply(state, seat, action, dice, random.Next);
            Assert.True(result.IsSuccess, $"Match {match}: {action} was rejected.");
            state = result.Value!.State;
        }

        Assert.Equal(TurnPhase.Finished, state.Phase);
        return state.Places[0] == botSeat;
    }

    /// <summary>
    /// Not a check but a tool for balance: the length of matches between bots and how often each pawn is in the winning loadout.
    /// Runs only with the number of matches in RUNEPAWN_SIMULATE, see Docs/simulation.md.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Simulate_matches_between_bots(int players)
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("RUNEPAWN_SIMULATE"), out var matches)) return;

        var results = Enumerable.Range(0, matches).AsParallel().Select(match => PlayBots(match, players)).ToList();

        var turns = results.Select(result => result.Turns).Order().ToList();
        output.WriteLine($"{players} players, {matches} matches. Turns: average {turns.Average():F0}, "
            + $"shortest tenth up to {turns[matches / 10]}, longest tenth from {turns[matches * 9 / 10]}. At 5 s a turn: {turns.Average() * 5 / 60:F1} min.");
        output.WriteLine($"Longest: {turns[^1] * 5 / 60.0:F1} min. The turn limit ended {results.Average(result => result.ReachedLimit ? 100.0 : 0):F1}% of matches "
            + $"and chose the winner of {results.Average(result => result.LimitChoseWinner ? 100.0 : 0):F1}%.");
        output.WriteLine("Wins with each pawn in the loadout, in %, and the standard error:");
        var played = results.SelectMany(result => result.Loadouts.SelectMany(
            (loadout, seat) => loadout.Pawns.Select(pawn => (Pawn: pawn.Id.Value, Won: seat == result.Winner))));
        foreach (var pawn in played.GroupBy(entry => entry.Pawn)
            .Select(group => (group.Key, Share: group.Average(entry => entry.Won ? 1.0 : 0), Count: group.Count()))
            .OrderByDescending(pawn => pawn.Share))
        {
            output.WriteLine($"{pawn.Key,-16}{pawn.Share * 100,6:F1} +-{Math.Sqrt(pawn.Share * (1 - pawn.Share) / pawn.Count) * 100:F1}");
        }
    }

    private (int Turns, int Winner, bool ReachedLimit, bool LimitChoseWinner, MatchLoadout[] Loadouts) PlayBots(int match, int players)
    {
        var rules = _services.GetRequiredService<IGameRules>();
        var bot = _services.GetRequiredService<IBotPlayer>();
        var random = new Random(match);
        MatchLoadout[] loadouts = [.. Enumerable.Range(0, players).Select(_ => RandomLoadout(random))];

        var state = rules.CreateGame(new MatchSetup(loadouts, match % players)).State;
        for (var i = 0; i < MaxActions && state.Phase != TurnPhase.Finished; i++)
        {
            var action = bot.ChooseAction(rules.GetView(state, state.ActiveSeat), rules.GetLegalActions(state));
            int? dice = action is RollDice or RerollDice ? random.Next(1, 7) : null;
            state = rules.Apply(state, state.ActiveSeat, action, dice, random.Next).Value!.State;
        }

        Assert.Equal(TurnPhase.Finished, state.Phase);
        return (state.TurnNumber, state.Places[0], state.FinishedSeats.Count < players - 1, state.FinishedSeats.Count == 0, loadouts);
    }

    /// <summary>
    /// A Berserker that always rages at once never comes home, so such a match has no end. The random player waits until home is near.
    /// </summary>
    private static bool IsHopeless(GameState state, GameAction action) =>
        action is UseAbility { Pawn: var pawn } && state.Seats[pawn.Seat].Pawns[pawn.Slot] is { Steps: < Board.HomeSteps / 2 } user && user.Type == PawnTypes.Berserker;

    private static MatchLoadout RandomLoadout(Random random) => new(
        [.. Pawns.OrderBy(_ => random.Next()).Take(Board.PawnsPerPlayer)],
        new CommanderDefinition(Commanders.Oracle, "oracle", "oracle", 1));

    /// <summary>As the Loadout module would define them, so that a new pawn or balance is played without a change here.</summary>
    private static PawnDefinition[] ReadPawns()
    {
        using var stream = typeof(BotAgainstRandomPlayerTests).Assembly.GetManifestResourceStream("characters.json")!;
        return [.. JsonNode.Parse(stream)!["pawns"]!.AsArray().Select(pawn => new PawnDefinition(
            new PawnTypeId((string)pawn!["id"]!), "", Define(pawn["ability"]!)))];
    }

    private static AbilityDefinition Define(JsonNode ability) => new(
        new AbilityId((string)ability["id"]!), "", "", Enum.Parse<AbilityKind>((string)ability["kind"]!),
        (int?)ability["usesPerLife"], Cooldown(ability["cooldownTurns"]));

    private static Dictionary<int, int>? Cooldown(JsonNode? turns) => turns switch
    {
        null => null,
        JsonObject each => each.ToDictionary(entry => int.Parse(entry.Key, CultureInfo.InvariantCulture), entry => (int)entry.Value!),
        _ => new() { [2] = (int)turns, [3] = (int)turns, [4] = (int)turns },
    };
}
