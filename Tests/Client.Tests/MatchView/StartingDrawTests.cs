using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class StartingDrawTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Light_goes_to_the_next_player_and_stops_on_the_drawn_one(int players)
    {
        for (var starting = 0; starting < players; starting++)
        {
            var lit = Enumerable.Range(0, StartingDraw.Jumps + 1).Select(jump => StartingDraw.PlayerAt(jump, players, starting)).ToList();
            Assert.Equal(starting, lit[^1]);
            Assert.All(lit.Zip(lit.Skip(1)), pair => Assert.Equal((pair.First + 1) % players, pair.Second));
        }
    }

    [Fact]
    public void Light_starts_fast_and_slows_down()
    {
        const int Steps = 10_000;
        var starts = Enumerable.Range(0, StartingDraw.Jumps + 1)
            .Select(jump => Enumerable.Range(0, Steps + 1).First(step => StartingDraw.JumpAt((float)step / Steps) >= jump) * MatchTuning.IntroDrawSeconds / Steps).ToList();
        var pauses = starts.Zip(starts.Skip(1), (from, to) => to - from).ToList();

        // Faster than this the plates of two players seem to flicker.
        Assert.InRange(pauses[0], 0.12, 0.15);
        Assert.InRange(pauses[^1], 0.5, 0.7);
        Assert.Equal(pauses.Order(), pauses);
    }
}
