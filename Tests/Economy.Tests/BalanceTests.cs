using System.Text.Json.Nodes;
using Runepawn.Contracts.Economy;
using Xunit;

namespace Runepawn.Server.Economy.Tests;

public sealed class BalanceTests
{
    /// <summary>A pawn that is neither owned from the start nor sold could never be played.</summary>
    [Fact]
    public void Every_character_can_be_owned()
    {
        using var stream = typeof(BalanceTests).Assembly.GetManifestResourceStream("characters.json")!;
        var characters = JsonNode.Parse(stream)!;
        var prices = EconomyBalance.Load().Prices;

        AssertCovered("pawns", prices.Pawns.Keys);
        AssertCovered("commanders", prices.Commanders.Keys);

        void AssertCovered(string kind, IEnumerable<string> sold)
        {
            var all = characters[kind]!.AsArray().Select(item => (string)item!["id"]!).ToHashSet();
            Assert.Empty(sold.Except(all));
            Assert.Empty(all.Except(sold).Except(characters["starter"]![kind]!.AsArray().Select(id => (string)id!)));
        }
    }

    public static TheoryData<string, Action<JsonNode>> Mistakes => new()
    {
        { "free pawn", b => b["prices"]!["pawns"]!["siren"]!["crowns"] = 0 },
        { "misspelled field", b => b["shop"]!["gift"] = 5 },
        { "missing field", b => b["levels"]!.AsObject().Remove("runes") },
        { "discount of everything", b => b["shop"]!["wholeSetPercent"] = 100 },
        { "place without crowns", b => b["matches"]!["crownsByPlace"]!["4"]!.AsArray().RemoveAt(0) },
        { "negative reward", b => b["matches"]!["firstWinCrowns"] = -1 },
        { "endless levels", b => b["levels"]!["firstLevelPoints"] = 0 },
    };

    [Theory]
    [MemberData(nameof(Mistakes), DisableDiscoveryEnumeration = true)]
    public void Wrong_numbers_are_rejected(string mistake, Action<JsonNode> breakIt)
    {
        var json = JsonNode.Parse(TestModule.Balance)!;
        EconomyBalance.Parse(json.ToJsonString());

        breakIt(json);

        Assert.True(Record.Exception(() => EconomyBalance.Parse(json.ToJsonString())) is InvalidDataException, mistake);
    }

    [Fact]
    public void One_match_can_give_many_levels()
    {
        var balance = EconomyBalance.Parse(TestModule.Balance);
        var account = new Account { Crowns = 0, Runes = 0, Points = 540 };

        var (rewards, points) = account.AddMatch(balance, place: 0, players: 2, againstPlayers: true);

        // Levels take 200 and 250 points here.
        Assert.Equal(100, points);
        Assert.Equal(new PlayerLevel(3, 190, 300), account.LevelIn(balance));
        Assert.Equal(
            [new(RewardReason.Match, 80, 0), new(RewardReason.FirstWin, 100, 0), new(RewardReason.LevelUp, 300, 10), new(RewardReason.LevelUp, 100, 10)],
            rewards);
        Assert.Equal(new Wallet(580, 20), account.Wallet);
    }
}
