using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Xunit;

namespace Runepawn.Client.Tests.Network;

public sealed class SessionTests
{
    [Fact]
    public async Task Guest_returns_to_the_same_account_after_a_restart()
    {
        await using var network = await NetworkFixture.CreateAsync();
        Assert.Null(network.Session.CurrentPlayer);

        var login = await network.Session.LoginAsGuestAsync();
        Assert.Equal(FakeServer.Player, login.Value!.Player);
        Assert.Equal(login.Value, network.Session.CurrentPlayer);

        await network.RestartClientAsync();
        Assert.Equal(login.Value, network.Session.CurrentPlayer);
        await network.Session.LoginAsGuestAsync();

        var logins = network.Server.Logins.ToArray();
        Assert.Equal(2, logins.Length);
        Assert.Equal((logins[0].DeviceId, logins[0].DeviceSecret), (logins[1].DeviceId, logins[1].DeviceSecret));
        Assert.Equal(32, Convert.FromBase64String(logins[0].DeviceSecret).Length);
    }

    [Fact]
    public async Task Remembered_player_is_logged_in_by_the_first_request()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.RestartClientAsync();

        Assert.True((await network.Loadout.GetLoadoutAsync()).IsSuccess);
        Assert.Equal(2, network.Server.CountCalls("login"));
    }

    [Fact]
    public async Task New_name_is_announced_and_survives_a_restart()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        Assert.Equal(ErrorCode.InvalidName, (await network.Profile.ChangeNameAsync("a")).Error?.Code);
        Assert.Empty(network.Bus.Events.OfType<NameChanged>());

        Assert.True((await network.Profile.ChangeNameAsync("Raven")).IsSuccess);
        Assert.Equal("Raven", Assert.Single(network.Bus.Events.OfType<NameChanged>()).Name);
        Assert.Equal("Raven", network.Session.CurrentPlayer?.DisplayName);

        await network.RestartClientAsync();
        Assert.Equal("Raven", network.Session.CurrentPlayer?.DisplayName);
    }

    [Fact]
    public async Task Request_without_a_login_is_refused()
    {
        await using var network = await NetworkFixture.CreateAsync();

        Assert.Equal(ErrorCode.Unauthorized, (await network.Loadout.GetLoadoutAsync()).Error?.Code);
        Assert.Equal(ErrorCode.Unauthorized, (await network.Matchmaking.JoinQueueAsync(default)).Error?.Code);
        Assert.Empty(network.Server.Calls);
        // Nobody was logged in, so nothing expired.
        Assert.DoesNotContain(network.Bus.Events, e => e is SessionExpired);
    }

    [Fact]
    public async Task Rejected_token_is_refreshed_once_for_many_requests()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        network.Server.AccessToken = "changed";

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => network.Loadout.GetLoadoutAsync()));

        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.Equal(1, network.Server.CountCalls("refresh"));
        Assert.Equal(1, network.Server.CountCalls("login"));
    }

    [Fact]
    public async Task Lost_refresh_reply_does_not_end_the_session()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        network.Server.AccessToken = "changed";
        network.Server.LoseNextRefreshReply = true;

        Assert.Equal(ErrorCode.NoConnection, (await network.Loadout.GetLoadoutAsync()).Error?.Code);
        Assert.True((await network.Loadout.GetLoadoutAsync()).IsSuccess);

        Assert.Equal(2, network.Server.CountCalls("login"));
        Assert.DoesNotContain(network.Bus.Events, e => e is SessionExpired);
    }

    [Fact]
    public async Task Session_expires_when_the_server_refuses_the_device()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        (network.Server.AccessToken, network.Server.RefreshToken) = ("changed", "changed");
        network.Server.LoginError = ErrorCode.InvalidDeviceCredentials;

        Assert.Equal(ErrorCode.Unauthorized, (await network.Loadout.GetLoadoutAsync()).Error?.Code);

        Assert.Null(network.Session.CurrentPlayer);
        Assert.Single(network.Bus.Events.OfType<SessionExpired>());
        await network.RestartClientAsync();
        Assert.Null(network.Session.CurrentPlayer);
    }

    [Fact]
    public async Task Logout_tells_the_server_and_keeps_the_device_account()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Matchmaking.JoinQueueAsync(default);

        Assert.True((await network.Session.LogoutAsync()).IsSuccess);

        Assert.Null(network.Session.CurrentPlayer);
        Assert.Contains("logout refresh1", network.Server.Calls);
        await Eventually.TrueAsync(() => network.Server.CountCalls("disconnect") == 1, "hub disconnection");
        Assert.Equal(ConnectionState.Disconnected, network.Bus.States[^1]);
        // Logging out is not a failure, so nothing tries to reconnect.
        await Task.Delay(200);
        Assert.Equal(1, network.Server.CountCalls("connect"));

        await network.RestartClientAsync();
        Assert.Null(network.Session.CurrentPlayer);
        await network.Session.LoginAsGuestAsync();
        Assert.Single(network.Server.Logins.Select(l => l.DeviceId).Distinct());
    }

    [Fact]
    public async Task Offline_calls_return_NoConnection_and_logout_still_works()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();
        await network.Server.StopAsync();

        Assert.Equal(ErrorCode.NoConnection, (await network.Session.LoginAsGuestAsync()).Error?.Code);
        Assert.Equal(ErrorCode.NoConnection, (await network.Loadout.GetCatalogAsync()).Error?.Code);
        Assert.Equal(ErrorCode.NoConnection, (await network.Match.GetActiveMatchAsync()).Error?.Code);
        Assert.Equal(ErrorCode.NoConnection, (await network.Matchmaking.JoinQueueAsync(default)).Error?.Code);
        Assert.Equal(ErrorCode.NoConnection, (await network.Matchmaking.LeaveQueueAsync()).Error?.Code);
        Assert.Equal([ConnectionState.Connecting, ConnectionState.Connected, ConnectionState.Reconnecting], network.Bus.States);
        Assert.True((await network.Session.LogoutAsync()).IsSuccess);
        Assert.Equal(ConnectionState.Disconnected, network.Bus.States[^1]);
        Assert.Null(network.Session.CurrentPlayer);
    }

    [Fact]
    public async Task Damaged_account_file_is_set_aside()
    {
        await using var network = await NetworkFixture.CreateAsync();
        await File.WriteAllTextAsync(network.AccountFile, "{ half a fi");
        await network.RestartClientAsync();

        Assert.True((await network.Session.LoginAsGuestAsync()).IsSuccess);
        Assert.Equal("{ half a fi", await File.ReadAllTextAsync(network.AccountFile + ".damaged"));
    }

    [Fact]
    public async Task Tokens_are_not_written_and_the_file_is_private()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        var text = await File.ReadAllTextAsync(network.AccountFile);
        Assert.DoesNotContain("access1", text);
        Assert.DoesNotContain("refresh1", text);
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(network.AccountFile));
    }

    [Fact]
    public async Task Loadout_requests_return_data_and_server_errors()
    {
        await using var network = await NetworkFixture.CreateLoggedInAsync();

        Assert.True((await network.Loadout.GetCatalogAsync()).IsSuccess);
        Assert.Equal(PawnTypes.Mvp, (await network.Loadout.GetCollectionAsync()).Value!.Pawns);
        var loadout = (await network.Loadout.GetLoadoutAsync()).Value!.Loadout;
        Assert.Equal(loadout.Pawns, (await network.Loadout.SaveLoadoutAsync(loadout)).Value!.Loadout.Pawns);
        Assert.Equal(ErrorCode.LoadoutIncomplete,
            (await network.Loadout.SaveLoadoutAsync(new PlayerLoadout([], Commanders.Oracle))).Error?.Code);
    }
}
