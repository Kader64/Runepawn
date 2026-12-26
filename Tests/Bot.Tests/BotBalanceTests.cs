using Xunit;

namespace Runepawn.Server.Bot.Tests;

public sealed class BotBalanceTests
{
    [Fact]
    public void Real_file_has_all_the_numbers()
    {
        var balance = BotBalance.Load();

        Assert.All([balance.PoisonTurns, balance.PullRange, balance.StunTurns, balance.SnowballStunTurns, balance.RageRolls, balance.BleedingTurns, balance.BackstabSlowMoves, balance.RuneShieldTurns, balance.CannonPushSteps, balance.CannonStunTurns, balance.OrderTiles, .. balance.Souls.Values],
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
                { "ability": { "id": "call_of_the_sea", "values": { "range": 14, "pullSteps": 1 } } },
                { "ability": { "id": "soul_harvest", "values": { "soulsFor2Players": 15, "soulsFor3Players": 25, "soulsFor4Players": 35 } } },
                { "ability": { "id": "charge", "values": { "stunTurns": 16 } } },
                { "ability": { "id": "snowball", "values": { "stunTurns": 17 } } },
                { "ability": { "id": "rage", "values": { "extraRolls": 18, "bleedingTurns": 19 } } },
                { "ability": { "id": "backstab", "values": { "slowMoves": 20 } } },
                { "ability": { "id": "rebirth", "values": { "chance": 20, "chancePerStack": 30 } } },
                { "ability": { "id": "starvation", "values": { "captures": {{captures}} } } },
                { "ability": { "id": "rune_of_protection", "values": { "shieldTurns": 22 } } },
                { "ability": { "id": "cannonball", "values": { "pushSteps": 23, "stunTurns": 24 } } },
                { "ability": { "id": "forward_order", "values": { "speedPower": 3, "speedMoves": 2 } } }
              ],
              "effects": { "speedSteps": 5 }
            }
            """);

        Assert.Equal((11, 14, 15, 16),
            (balance.PoisonTurns, balance.PullRange, balance.Souls[2], balance.StunTurns));
        Assert.Equal((18, 19, 20), (balance.RageRolls, balance.BleedingTurns, balance.BackstabSlowMoves));
        Assert.Equal((17, 0.2, 0.8, 1), (balance.SnowballStunTurns, balance.RebirthChance(0), balance.RebirthChance(2), balance.RebirthChance(3)));
        Assert.Equal((22, 23, 24), (balance.RuneShieldTurns, balance.CannonPushSteps, balance.CannonStunTurns));
        Assert.Equal(30, balance.OrderTiles);
        Assert.Equal((25, 35), (balance.Souls[3], balance.Souls[4]));
        Assert.Equal(captured, balance.StarvationCaptures(pawns));
    }
}
