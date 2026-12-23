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
public sealed class BotAgainstRandomPlayerTests(ITestOutputHelper output)
{
    private const int Matches = 1_000;
    private const int MaxActions = 20_000;

    /// <summary>
    /// Random play wins about 500 matches, and more than 600 only once in billions of runs,
    /// so the threshold tells the bot apart from luck.
    /// </summary>
    private const int RequiredWins = 600;

    private static readonly AbilityDefinition[] AbilityDefinitions =
    [
        Definition(Abilities.Scent, AbilityKind.Passive, null),
        Definition(Abilities.FoolsImmunity, AbilityKind.Passive, null),
        Definition(Abilities.Teleport, AbilityKind.ActiveTurn, 2),
        Definition(Abilities.ToxicShot, AbilityKind.Active, 1),
        Definition(Abilities.PlaceTrap, AbilityKind.Active, 3),
        Definition(Abilities.Backstab, AbilityKind.Active, 1),
        Definition(Abilities.EternalFlame, AbilityKind.Passive, null),
        Definition(Abilities.SoulHarvest, AbilityKind.Passive, null),
        Definition(Abilities.Charge, AbilityKind.ActiveTurn, 1),
        Definition(Abilities.Starvation, AbilityKind.Passive, null),
        Definition(Abilities.CallOfTheSea, AbilityKind.Passive, null),
    ];

    private static readonly PawnDefinition[] Pawns =
        [.. PawnTypes.All.Zip(AbilityDefinitions, (type, ability) => new PawnDefinition(type, type.Value, ability))];

    private readonly ServiceProvider _services =
        new ServiceCollection().AddBot().AddGameRules().BuildServiceProvider();

    [Fact]
    public void Bot_always_plays_legally_and_wins_more_often_than_a_random_player()
    {
        var wins = Enumerable.Range(0, Matches).AsParallel().Count(BotWins);

        output.WriteLine($"The bot won {wins} of {Matches} matches.");
        Assert.True(wins >= RequiredWins, $"The bot won only {wins} of {Matches} matches.");
    }

    /// <summary>The bot changes seats every match and the starting seat every two, so neither has an advantage.</summary>
    private bool BotWins(int match)
    {
        var rules = _services.GetRequiredService<IGameRules>();
        var bot = _services.GetRequiredService<IBotPlayer>();
        var random = new Random(match);
        var botSeat = match % 2;

        var state = rules.CreateGame(new MatchSetup([RandomLoadout(random), RandomLoadout(random)], match / 2 % 2)).State;
        for (var i = 0; i < MaxActions && state.Phase != TurnPhase.Finished; i++)
        {
            var legal = rules.GetLegalActions(state);
            var seat = state.ActiveSeat;
            var action = seat == botSeat
                ? bot.ChooseAction(rules.GetView(state, seat), legal)
                : legal[random.Next(legal.Count)].Action;

            Assert.Contains(action, legal.Select(l => l.Action));
            int? dice = action is RollDice or RerollDice ? random.Next(1, 7) : null;
            var result = rules.Apply(state, seat, action, dice);
            Assert.True(result.IsSuccess, $"Match {match}: {action} was rejected.");
            state = result.Value!.State;
        }

        Assert.Equal(TurnPhase.Finished, state.Phase);
        return state.WinnerSeat == botSeat;
    }

    private static MatchLoadout RandomLoadout(Random random) => new(
        [.. Pawns.OrderBy(_ => random.Next()).Take(Board.PawnsPerPlayer)],
        new CommanderDefinition(Commanders.Oracle, "oracle", "oracle", 1));

    private static AbilityDefinition Definition(AbilityId id, AbilityKind kind, int? uses) =>
        new(id, id.Value, id.Value, kind, uses);
}
