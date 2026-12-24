using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class RoundInfoTests
{
    [Theory]
    [InlineData(1, "Calm", false, null, null)]
    [InlineData(25, "Calm", false, null, null)]
    [InlineData(26, "Calm", false, 5, null)]
    [InlineData(30, "Calm", false, 1, null)]
    [InlineData(31, "Double", true, null, null)]
    [InlineData(50, "Double", true, null, null)]
    [InlineData(51, "Ending", true, null, 10)]
    [InlineData(57, "Ending", true, null, 4)]
    [InlineData(58, "Last", true, null, 3)]
    [InlineData(60, "Last", true, null, 1)]
    public void Counter_warns_before_double_moves_and_before_the_end(int round, string stage, bool isDouble, int? toDouble, int? left) =>
        Assert.Equal(new RoundInfo(round, Enum.Parse<RoundStage>(stage), isDouble, toDouble, left), RoundInfo.Of(round, 31, 60));

    [Fact]
    public void Match_without_limits_only_counts() =>
        Assert.Equal(new RoundInfo(200, RoundStage.Calm, false, null, null), RoundInfo.Of(200, null, null));
}
