using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class RoundInfoTests
{
    [Theory]
    [InlineData(1, "Calm", false, null)]
    [InlineData(25, "Calm", false, null)]
    [InlineData(30, "Calm", false, null)]
    [InlineData(31, "Double", true, null)]
    [InlineData(50, "Double", true, null)]
    [InlineData(51, "Ending", true, 60)]
    [InlineData(57, "Ending", true, 60)]
    [InlineData(58, "Last", true, 60)]
    [InlineData(60, "Last", true, 60)]
    public void Counter_changes_with_double_moves_and_before_the_end(int round, string stage, bool isDouble, int? limit) =>
        Assert.Equal(new RoundInfo(round, Enum.Parse<RoundStage>(stage), isDouble, limit), RoundInfo.Of(round, 31, 60));

    [Fact]
    public void Match_without_limits_only_counts() =>
        Assert.Equal(new RoundInfo(200, RoundStage.Calm, false, null), RoundInfo.Of(200, null, null));
}
