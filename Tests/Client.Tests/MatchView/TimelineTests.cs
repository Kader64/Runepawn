using Runepawn.Client.MatchView.Logic;
using Xunit;

namespace Runepawn.Client.Tests.MatchView;

public sealed class TimelineTests
{
    private readonly Timeline _timeline = new();

    [Fact]
    public void Waiting_ends_as_soon_as_the_condition_is_met()
    {
        var isDone = false;
        var wait = _timeline.WaitUntilAsync(() => isDone, atMost: 3);

        _timeline.Advance(1);
        Assert.False(wait.IsCompleted);
        isDone = true;
        _timeline.Advance(0.01);
        Assert.True(wait.IsCompletedSuccessfully);
    }

    [Fact]
    public void Waiting_never_takes_longer_than_allowed()
    {
        var wait = _timeline.WaitUntilAsync(() => false, atMost: 3);

        _timeline.Advance(2.9);
        Assert.False(wait.IsCompleted);
        _timeline.Advance(0.2);
        Assert.True(wait.IsCompletedSuccessfully);
    }

    [Fact]
    public void Nothing_waits_when_the_condition_is_already_met() =>
        Assert.True(_timeline.WaitUntilAsync(() => true, atMost: 3).IsCompletedSuccessfully);
}
