using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Identity.Tests;

public sealed class IdentityTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private readonly GuestLoginRequest _device = NewDevice();
    private TestModule _module = null!;

    public async Task InitializeAsync() => _module = await TestModule.StartAsync(database.ConnectionString);
    public async Task DisposeAsync() => await _module.DisposeAsync();

    [Fact]
    public async Task New_device_gets_an_account_and_announces_it_once()
    {
        var first = await LoginAsync(_device);
        var second = await LoginAsync(_device);
        var other = await LoginAsync(NewDevice());

        Assert.Matches(@"^Guest\d{6}$", first.DisplayName);
        Assert.Equal((first.Player, first.DisplayName), (second.Player, second.DisplayName));
        Assert.NotEqual(first.Player, other.Player);
        Assert.Equal([first.Player, other.Player], _module.Events.Registered);
    }

    [Fact]
    public async Task Guest_returns_to_the_same_account_after_a_server_restart()
    {
        var before = await LoginAsync(_device);

        await using var restarted = await TestModule.StartAsync(database.ConnectionString);
        var refreshed = await restarted.Identity.RefreshAsync(new RefreshTokenRequest(before.RefreshToken));
        var loggedIn = await restarted.Identity.LoginAsGuestAsync(_device);

        Assert.Equal(before.Player, refreshed.Value!.Player);
        Assert.Equal(before.Player, loggedIn.Value!.Player);
        Assert.Empty(restarted.Events.Registered);
    }

    [Fact]
    public async Task Name_can_be_changed_at_once_and_then_once_a_day()
    {
        var player = (await LoginAsync(_device)).Player;
        var joined = _module.Clock.GetUtcNow();
        Assert.Equal(0, (await _module.Identity.GetProfileAsync(player)).Value!.NameChangeInMs);
        _module.Clock.Advance(TimeSpan.FromHours(1));

        var changed = (await ChangeAsync("Żółw 7")).Value!;
        Assert.Equal(("Żółw 7", 86_400_000), (changed.DisplayName, changed.NameChangeInMs));
        Assert.Equal(joined, changed.JoinedAt, TimeSpan.FromMilliseconds(1));
        Assert.Equal("Żółw 7", (await _module.Directory.FindAsync(player))!.DisplayName);

        _module.Clock.Advance(TimeSpan.FromHours(23));
        Assert.True((await ChangeAsync("Żółw 7")).IsSuccess);
        Assert.Equal(new Error(ErrorCode.NameChangeBlocked, null, 3_600_000), (await ChangeAsync("Lis")).Error);
        _module.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal("Lis", (await ChangeAsync("Lis")).Value!.DisplayName);

        Task<Result<ProfileResponse>> ChangeAsync(string name) => _module.Identity.ChangeNameAsync(player, new ChangeNameRequest(name));
    }

    [Theory]
    [InlineData("Li")]
    [InlineData("Nazwa15znakow12")]
    [InlineData(" Lis")]
    [InlineData("Lis  Pies")]
    [InlineData("Lis\n")]
    [InlineData("Lis_1")]
    [InlineData("Лис")]
    public async Task Wrong_name_is_refused(string name)
    {
        var player = await LoginAsync(_device);

        Assert.Equal(ErrorCode.InvalidName, (await _module.Identity.ChangeNameAsync(player.Player, new ChangeNameRequest(name))).Error?.Code);
        Assert.Equal(player.DisplayName, (await _module.Identity.GetProfileAsync(player.Player)).Value!.DisplayName);
    }

    [Fact]
    public async Task Wrong_secret_is_rejected()
    {
        await LoginAsync(_device);

        var result = await _module.Identity.LoginAsGuestAsync(NewDevice() with { DeviceId = _device.DeviceId });

        Assert.Equal(ErrorCode.InvalidDeviceCredentials, result.Error?.Code);
    }

    public static TheoryData<string> InvalidSecrets => new()
    {
        "",
        "not base64!",
        Convert.ToBase64String(new byte[31]),
        Convert.ToBase64String(new byte[1000]),
    };

    [Theory]
    [MemberData(nameof(InvalidSecrets))]
    public async Task Malformed_secret_is_an_invalid_request(string secret)
    {
        var result = await _module.Identity.LoginAsGuestAsync(new GuestLoginRequest(Guid.NewGuid(), secret));

        Assert.Equal(ErrorCode.InvalidRequest, result.Error?.Code);
        Assert.Empty(_module.Events.Registered);
    }

    [Fact]
    public async Task Empty_device_id_is_an_invalid_request()
    {
        var result = await _module.Identity.LoginAsGuestAsync(_device with { DeviceId = Guid.Empty });

        Assert.Equal(ErrorCode.InvalidRequest, result.Error?.Code);
    }

    [Fact]
    public async Task Simultaneous_first_logins_share_one_account()
    {
        var logins = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => LoginAsync(_device))));

        var player = Assert.Single(logins.Select(l => l.Player).Distinct());
        Assert.All(_module.Events.Registered, registered => Assert.Equal(player, registered));
    }

    [Fact]
    public async Task Interrupted_registration_is_announced_again()
    {
        _module.Events.OnRegistered = _ => throw new InvalidOperationException("The server stopped.");
        await Assert.ThrowsAsync<InvalidOperationException>(() => LoginAsync(_device));
        _module.Events.OnRegistered = _ => Task.CompletedTask;

        var player = (await LoginAsync(_device)).Player;

        Assert.Equal([player, player], _module.Events.Registered);
    }

    [Fact]
    public async Task Registration_finishes_when_the_client_disconnects()
    {
        using var disconnected = new CancellationTokenSource();
        _module.Events.OnRegistered = _ => disconnected.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _module.Identity.LoginAsGuestAsync(_device, disconnected.Token));

        await LoginAsync(_device);

        Assert.Single(_module.Events.Registered);
    }

    [Fact]
    public async Task Access_token_passes_the_checks_of_the_Host_until_it_expires()
    {
        var login = await LoginAsync(_device);

        var valid = await ValidateAsync(login.AccessToken, login.AccessTokenExpiresAt.AddSeconds(-1));
        var expired = await ValidateAsync(login.AccessToken, login.AccessTokenExpiresAt);

        Assert.True(valid.IsValid, valid.Exception?.Message);
        Assert.Equal(login.Player.ToString(), valid.Claims["sub"]);
        Assert.IsType<SecurityTokenInvalidLifetimeException>(expired.Exception);
        Assert.InRange(login.AccessTokenExpiresAt - _module.Clock.GetUtcNow(), TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task Refresh_returns_new_tokens_for_the_same_player()
    {
        var login = await LoginAsync(_device);
        _module.Clock.Advance(TimeSpan.FromMinutes(20));

        var refreshed = (await RefreshAsync(login.RefreshToken)).Value!;

        Assert.Equal((login.Player, login.DisplayName), (refreshed.Player, refreshed.DisplayName));
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.True(refreshed.AccessTokenExpiresAt > login.AccessTokenExpiresAt);
        Assert.True((await RefreshAsync(refreshed.RefreshToken)).IsSuccess);
    }

    [Fact]
    public async Task Reused_refresh_token_ends_only_its_own_session()
    {
        var other = await LoginAsync(_device);
        var login = await LoginAsync(_device);
        var refreshed = (await RefreshAsync(login.RefreshToken)).Value!;

        await AssertRejectedAsync(login.RefreshToken);
        await AssertRejectedAsync(refreshed.RefreshToken);
        Assert.True((await RefreshAsync(other.RefreshToken)).IsSuccess);
    }

    [Fact]
    public async Task Refresh_token_works_once_even_when_sent_simultaneously()
    {
        var token = (await LoginAsync(_device)).RefreshToken;

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => RefreshAsync(token))));

        Assert.True(results.Count(r => r.IsSuccess) <= 1);
    }

    [Fact]
    public async Task Refresh_token_expires_after_30_days_without_use()
    {
        var login = await LoginAsync(_device);
        _module.Clock.Advance(TimeSpan.FromDays(29));
        var refreshed = (await RefreshAsync(login.RefreshToken)).Value!;
        _module.Clock.Advance(TimeSpan.FromDays(30));

        await AssertRejectedAsync(refreshed.RefreshToken);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task Unknown_refresh_token_is_rejected(string token) => await AssertRejectedAsync(token);

    [Fact]
    public async Task Logout_revokes_the_token_but_keeps_the_account()
    {
        var login = await LoginAsync(_device);

        Assert.True((await _module.Identity.LogoutAsync(login.Player, new LogoutRequest(login.RefreshToken))).IsSuccess);

        await AssertRejectedAsync(login.RefreshToken);
        Assert.True((await _module.Identity.LogoutAsync(login.Player, new LogoutRequest(login.RefreshToken))).IsSuccess);
        Assert.Equal(login.Player, (await LoginAsync(_device)).Player);
    }

    [Fact]
    public async Task Logout_does_not_touch_the_session_of_another_player()
    {
        var victim = await LoginAsync(_device);
        var other = await LoginAsync(NewDevice());

        await _module.Identity.LogoutAsync(other.Player, new LogoutRequest(victim.RefreshToken));

        Assert.True((await RefreshAsync(victim.RefreshToken)).IsSuccess);
    }

    [Fact]
    public async Task Database_holds_only_hashes()
    {
        var login = await LoginAsync(_device);
        var secret = Convert.FromBase64String(_device.DeviceSecret);

        var devices = await database.DumpAsync("identity.guest_devices");
        var stored = devices + await database.DumpAsync("identity.sessions") + await database.DumpAsync("identity.players");

        Assert.Contains(Convert.ToHexStringLower(SHA256.HashData(secret)), devices);
        foreach (var forbidden in new[]
        {
            Convert.ToHexStringLower(secret),
            Convert.ToHexStringLower(Encoding.UTF8.GetBytes(_device.DeviceSecret)),
            _device.DeviceSecret,
            login.RefreshToken,
            Convert.ToHexStringLower(Base64UrlEncoder.DecodeBytes(login.RefreshToken)[16..]),
        })
            Assert.DoesNotContain(forbidden, stored);
    }

    [Fact]
    public async Task Directory_finds_existing_players()
    {
        var login = await LoginAsync(_device);

        Assert.Equal(new PlayerSummary(login.Player, login.DisplayName), await _module.Directory.FindAsync(login.Player));
        Assert.Null(await _module.Directory.FindAsync(PlayerId.New()));
    }

    private static GuestLoginRequest NewDevice() =>
        new(Guid.NewGuid(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

    private async Task<AuthResponse> LoginAsync(GuestLoginRequest device)
    {
        var result = await _module.Identity.LoginAsGuestAsync(device);
        Assert.Null(result.Error);
        return result.Value!;
    }

    private Task<Result<AuthResponse>> RefreshAsync(string token) =>
        _module.Identity.RefreshAsync(new RefreshTokenRequest(token));

    private async Task AssertRejectedAsync(string token) =>
        Assert.Equal(ErrorCode.InvalidRefreshToken, (await RefreshAsync(token)).Error?.Code);

    /// <summary>The same rules as in the Host, but at a chosen moment.</summary>
    private static Task<TokenValidationResult> ValidateAsync(string token, DateTimeOffset now) =>
        new JsonWebTokenHandler { MapInboundClaims = false }.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = TestModule.Jwt.Issuer,
            ValidAudience = TestModule.Jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(TestModule.Jwt.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            LifetimeValidator = (notBefore, expires, _, _) => notBefore <= now.UtcDateTime && now.UtcDateTime < expires,
        });
}
