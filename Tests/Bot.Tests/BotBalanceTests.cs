using Xunit;

namespace Runepawn.Server.Bot.Tests;

public sealed class BotBalanceTests
{
    [Fact]
    public void Real_file_has_all_the_numbers()
    {
        var balance = BotBalance.Load();

        Assert.All([balance.PoisonTurns, balance.FireRadius, balance.BurningTurns, balance.PullRange, balance.StunTurns, .. balance.Souls.Values],
            number => Assert.True(number > 0));
        Assert.InRange(balance.StarvationCaptures(3), 1, 3);
    }

    [Theory]
    [InlineData("\"half\"", 3, 2)]
    [InlineData("\"all\"", 3, 3)]
    [InlineData("2", 3, 2)]
    [InlineData("2", 1, 1)]
    public void Numbers_come_from_the_file(string captures, int pawns, int captured)
    {
        var balance = BotBalance.Parse($$"""
            {
              "pawns": [
                { "ability": { "id": "toxic_shot", "values": { "poisonTurns": 11 } } },
                { "ability": { "id": "eternal_flame", "values": { "radius": 12, "burningTurns": 13 } } },
                { "ability": { "id": "call_of_the_sea", "values": { "range": 14, "pullSteps": 1 } } },
                { "ability": { "id": "soul_harvest", "values": { "soulsFor2Players": 15, "soulsFor3Players": 25, "soulsFor4Players": 35 } } },
                { "ability": { "id": "charge", "values": { "stunTurns": 16 } } },
                { "ability": { "id": "starvation", "values": { "captures": {{captures}} } } }
              ]
            }
            """);

        Assert.Equal((11, 12, 13, 14, 15, 16),
            (balance.PoisonTurns, balance.FireRadius, balance.BurningTurns, balance.PullRange, balance.Souls[2], balance.StunTurns));
        Assert.Equal((25, 35), (balance.Souls[3], balance.Souls[4]));
        Assert.Equal(captured, balance.StarvationCaptures(pawns));
    }
}
