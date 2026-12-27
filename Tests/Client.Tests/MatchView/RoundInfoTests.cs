using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class RoundInfoTests
{
    [Theory]
    [InlineData(1, "Calm", null)]
    [InlineData(25, "Calm", null)]
    [InlineData(30, "Calm", null)]
    [InlineData(50, "Calm", null)]
    [InlineData(51, "Ending", 60)]
    [InlineData(57, "Ending", 60)]
    [InlineData(58, "Last", 60)]
    [InlineData(60, "Last", 60)]
    public void Counter_changes_before_the_end(int round, string stage, int? limit) =>
        Assert.Equal(new RoundInfo(round, Enum.Parse<RoundStage>(stage), limit), RoundInfo.Of(round, 60));

    [Fact]
    public void Match_without_a_limit_only_counts() =>
        Assert.Equal(new RoundInfo(200, RoundStage.Calm, null), RoundInfo.Of(200, null));
}
