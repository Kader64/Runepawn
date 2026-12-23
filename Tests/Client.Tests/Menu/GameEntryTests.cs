using Runepawn.Client.Menu;
using Runepawn.Client.Tests.Menu;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Client.Tests.MenuLogic;

public sealed class GameEntryTests
{
    private readonly FakeServer _server = new(null!);
    private readonly List<float> _progress = [];

    [Fact]
    public async Task New_player_goes_to_login()
    {
        Assert.Equal(new EntryResult(ScreenId.Login), await ResumeAsync());
        Assert.Null(_server.CurrentPlayer);
    }

    [Fact]
    public async Task Returning_player_goes_home_and_the_bar_only_grows()
    {
        _server.CurrentPlayer = FakeServer.Player;

        Assert.Equal(new EntryResult(ScreenId.Home), await ResumeAsync());
        Assert.Equal(_progress.Order(), _progress);
        Assert.Equal(1, _progress[^1]);
    }

    [Fact]
    public async Task Ongoing_match_comes_first()
    {
        _server.CurrentPlayer = FakeServer.Player;
        _server.ActiveMatch = MatchId.New();

        Assert.Equal(new EntryResult(ScreenId.Match), await ResumeAsync());
    }

    [Fact]
    public async Task Failed_match_check_is_an_error()
    {
        _server.CurrentPlayer = FakeServer.Player;
        _server.ActiveMatchError = ErrorCode.NoConnection;

        Assert.Equal(ErrorCode.NoConnection, (await ResumeAsync()).Error?.Code);
    }

    private Task<EntryResult> ResumeAsync() =>
        new GameEntry(_server, _server).ResumeAsync((_, done) => _progress.Add(done));
}
