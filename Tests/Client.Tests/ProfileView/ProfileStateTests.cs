using Runepawn.Client.ProfileView;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;
using Xunit;

namespace Runepawn.Client.Tests.ProfileView;

public sealed class ProfileStateTests
{
    private readonly FakeServer _server = new();
    private readonly ProfileState _profile;

    public ProfileStateTests() => _profile = new ProfileState(_server, _server, _server);

    [Fact]
    public async Task Starts_with_the_mode_played_last_and_keeps_the_choice()
    {
        await _profile.LoadAsync();
        Assert.Equal(GameMode.FourPlayers, _profile.Matches.Mode);
        Assert.Equal(new CollectionCount(4, 7, 1, 2), _profile.Collection);

        _profile.Mode = GameMode.BotMatch;
        await _profile.LoadAsync();
        Assert.Equal(12, _profile.Matches.Played);
    }

    [Fact]
    public async Task Failure_is_reported_only_when_there_is_nothing_to_show()
    {
        _server.Failure = ErrorCode.NoConnection;
        await _profile.LoadAsync();
        Assert.Equal((false, ErrorCode.NoConnection), (_profile.IsLoaded, _profile.LoadError?.Code));

        _server.Failure = null;
        await _profile.LoadAsync();
        _server.Failure = ErrorCode.NoConnection;
        await _profile.LoadAsync();
        Assert.True(_profile.IsLoaded);
        Assert.Null(_profile.LoadError);
    }

    [Fact]
    public async Task Refused_change_of_the_name_tells_how_long_to_wait()
    {
        await _profile.LoadAsync();
        _server.Refusal = new Error(ErrorCode.NameChangeBlocked, RetryAfterMs: 3_600_000);

        Assert.Equal(ErrorCode.NameChangeBlocked, (await _profile.ChangeNameAsync("Raven"))?.Code);
        Assert.InRange(_profile.NameBlockedFor.TotalMinutes, 59, 60);
        Assert.Equal("Kader", _profile.Profile.DisplayName);
    }
}
