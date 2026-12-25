using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Server.Host.Rest;
using Xunit;

namespace Runepawn.Server.Host.Tests;

public sealed class RestTests : IAsyncLifetime
{
    private readonly FakeModules _modules = new();
    private readonly PlayerId _player = PlayerId.New();
    private TestServer _server = null!;

    public async Task InitializeAsync() => _server = await TestServer.StartAsync(_modules.Register);
    public async Task DisposeAsync() => await _server.DisposeAsync();

    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "POST", ApiRoutes.Logout },
        { "GET", ApiRoutes.Profile },
        { "PUT", ApiRoutes.ProfileName },
        { "GET", ApiRoutes.Statistics },
        { "GET", ApiRoutes.Catalog },
        { "GET", ApiRoutes.Collection },
        { "GET", ApiRoutes.Loadout },
        { "PUT", ApiRoutes.Loadout },
        { "GET", ApiRoutes.Wallet },
        { "GET", ApiRoutes.Shop },
        { "POST", ApiRoutes.BuyPawn },
        { "POST", ApiRoutes.BuyCommander },
        { "POST", ApiRoutes.BuySet },
        { "POST", ApiRoutes.TakeGift },
        { "GET", ApiRoutes.ActiveMatch },
        { "GET", ApiRoutes.LeavePenalty },
        { "POST", GameHub.Route + "/negotiate" },
    };

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Request_without_a_token_is_rejected(string method, string route)
    {
        var response = await _server.SendAsync(new HttpMethod(method), route);

        await response.AssertErrorAsync(HttpStatusCode.Unauthorized, ErrorCode.Unauthorized);
        Assert.Empty(_modules.Calls);
    }

    public static TheoryData<string, string> InvalidTokens => new()
    {
        { "expired", TestServer.Token(PlayerId.New(), expiresIn: TimeSpan.FromSeconds(-1)) },
        { "another key", TestServer.Token(PlayerId.New(), key: Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))) },
        { "another issuer", TestServer.Token(PlayerId.New(), issuer: "x") },
        { "another audience", TestServer.Token(PlayerId.New(), audience: "x") },
        { "another algorithm", TestServer.Token(PlayerId.New(), algorithm: SecurityAlgorithms.HmacSha384) },
        { "no player ID", TestServer.Token(PlayerId.New(), subject: "admin") },
        { "garbage", "abc" },
    };

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task Invalid_token_is_rejected(string reason, string token)
    {
        var response = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Loadout, token);

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, reason);
        Assert.Empty(_modules.Calls);
    }

    [Fact]
    public async Task Token_in_the_query_works_only_for_the_hub()
    {
        var query = "?access_token=" + TestServer.Token(_player);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _server.SendAsync(HttpMethod.Get, ApiRoutes.Loadout + query)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await _server.SendAsync(HttpMethod.Post, GameHub.Route + "/negotiate" + query + "&negotiateVersion=1")).StatusCode);
    }

    [Fact]
    public async Task Login_and_refresh_need_no_token()
    {
        var device = Guid.NewGuid();

        await (await PostAsync(ApiRoutes.GuestLogin, new GuestLoginRequest(device, "secret"))).ReadAsync<AuthResponse>();
        await (await PostAsync(ApiRoutes.Refresh, new RefreshTokenRequest("r1"))).ReadAsync<AuthResponse>();

        Assert.Equal([$"login {device}", "refresh r1"], _modules.Calls);
    }

    [Fact]
    public async Task Player_comes_from_the_token()
    {
        var token = TestServer.Token(_player);

        var logout = await _server.SendAsync(HttpMethod.Post, ApiRoutes.Logout, token, Json(new LogoutRequest("r1")));
        var saved = await _server.SendAsync(HttpMethod.Put, ApiRoutes.Loadout, token, Json(new SaveLoadoutRequest(FakeModules.SavedLoadout)));
        var loadout = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Loadout, token);
        var collection = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Collection, token);
        var catalog = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Catalog, token);
        var active = await _server.SendAsync(HttpMethod.Get, ApiRoutes.ActiveMatch, token);
        var penalty = await _server.SendAsync(HttpMethod.Get, ApiRoutes.LeavePenalty, token);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(FakeModules.SavedLoadout.Pawns, (await saved.ReadAsync<LoadoutResponse>()).Loadout.Pawns);
        Assert.Equal(FakeModules.SavedLoadout.Pawns, (await loadout.ReadAsync<LoadoutResponse>()).Loadout.Pawns);
        Assert.Equal(PawnTypes.Mvp, (await collection.ReadAsync<CollectionResponse>()).Pawns);
        await catalog.ReadAsync<CatalogResponse>();
        Assert.Equal(FakeModules.ActiveMatch, (await active.ReadAsync<ActiveMatchResponse>()).Match);
        Assert.Equal(90_000, (await penalty.ReadAsync<LeavePenaltyResponse>()).BlockedForMs);
        Assert.Equal(
            [$"logout {_player} r1", $"save {_player}", $"loadout {_player}", $"collection {_player}", $"activeMatch {_player}",
                $"leavePenalty {_player}"],
            _modules.Calls);
    }

    [Fact]
    public async Task Shop_requests_reach_the_economy()
    {
        var token = TestServer.Token(_player);

        var wallet = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Wallet, token);
        Assert.Equal(FakeModules.Shop.Wallet, (await wallet.ReadAsync<WalletResponse>()).Wallet);
        foreach (var response in new[]
        {
            await _server.SendAsync(HttpMethod.Get, ApiRoutes.Shop, token),
            await _server.SendAsync(HttpMethod.Post, ApiRoutes.BuyPawn, token, Json(new BuyPawnRequest(PawnTypes.Siren, Currency.Crowns, 1000))),
            await _server.SendAsync(HttpMethod.Post, ApiRoutes.BuyCommander, token, Json(new BuyCommanderRequest(Commanders.Herald, Currency.Runes, 100))),
            await _server.SendAsync(HttpMethod.Post, ApiRoutes.BuySet, token, Json(new BuySetRequest(new PawnSetId("mages"), 160))),
            await _server.SendAsync(HttpMethod.Post, ApiRoutes.TakeGift, token, Json(new TakeGiftRequest())),
        })
            Assert.Equal(FakeModules.Shop.Wallet, (await response.ReadAsync<ShopResponse>()).Wallet);

        Assert.Equal(
            [$"wallet {_player}", $"shop {_player}", $"buy {_player} siren 1000 Crowns", $"buy {_player} herald 100 Runes",
                $"buy {_player} mages 160", $"gift {_player}"],
            _modules.Calls);
    }

    [Theory]
    [InlineData(ErrorCode.InvalidDeviceCredentials, HttpStatusCode.Unauthorized)]
    [InlineData(ErrorCode.LoadoutIncomplete, HttpStatusCode.Conflict)]
    [InlineData(ErrorCode.InvalidRequest, HttpStatusCode.BadRequest)]
    public async Task Module_error_becomes_an_error_response(ErrorCode code, HttpStatusCode status)
    {
        _modules.Error = new Error(code);

        var response = await PostAsync(ApiRoutes.GuestLogin, new GuestLoginRequest(Guid.NewGuid(), "secret"));

        await response.AssertErrorAsync(status, code);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"refreshToken":"r"}""")]
    [InlineData("""{"version":4}""")]
    public async Task Malformed_body_is_an_invalid_request(string json)
    {
        var response = await _server.SendAsync(HttpMethod.Post, ApiRoutes.Refresh,
            body: new StringContent(json, Encoding.UTF8, "application/json"));

        await response.AssertErrorAsync(HttpStatusCode.BadRequest, ErrorCode.InvalidRequest);
    }

    [Fact]
    public async Task Too_large_body_is_rejected()
    {
        var response = await PostAsync(ApiRoutes.Refresh, new RefreshTokenRequest(new string('r', HostApp.MaxRequestBytes)));

        await response.AssertErrorAsync(HttpStatusCode.RequestEntityTooLarge, ErrorCode.InvalidRequest);
        Assert.Empty(_modules.Calls);
    }

    [Fact]
    public async Task Too_many_logins_from_one_address_are_rejected()
    {
        for (var i = 0; i < LoginLimit.RequestsPerMinute; i++)
            (await PostAsync(ApiRoutes.GuestLogin, new GuestLoginRequest(Guid.NewGuid(), "secret"))).EnsureSuccessStatusCode();

        var login = await PostAsync(ApiRoutes.GuestLogin, new GuestLoginRequest(Guid.NewGuid(), "secret"));
        var refresh = await PostAsync(ApiRoutes.Refresh, new RefreshTokenRequest("r"));
        var game = await _server.SendAsync(HttpMethod.Get, ApiRoutes.Loadout, TestServer.Token(_player));

        await login.AssertErrorAsync(HttpStatusCode.TooManyRequests, ErrorCode.ServerUnavailable);
        await refresh.AssertErrorAsync(HttpStatusCode.TooManyRequests, ErrorCode.ServerUnavailable);
        Assert.Equal(HttpStatusCode.OK, game.StatusCode);
    }

    [Fact]
    public async Task Players_behind_the_trusted_proxy_have_separate_login_limits()
    {
        await using var server = await TestServer.StartAsync(_modules.Register, "--TrustedProxy", "127.0.0.1");

        Assert.Equal(HttpStatusCode.TooManyRequests, await LastLoginAsync(server, _ => "203.0.113.1"));
        // Only the last address counts, because the player can send the earlier ones.
        Assert.Equal(HttpStatusCode.TooManyRequests, await LastLoginAsync(server, i => $"198.51.100.{i}, 203.0.113.2"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await LastLoginAsync(server, i => $"2001:db8::{i + 1:x}"));
        Assert.Equal(HttpStatusCode.OK, await LastLoginAsync(server, i => $"203.0.113.{i + 3}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("192.0.2.1")]
    public async Task Forwarded_address_from_anyone_else_is_ignored(string proxy)
    {
        await using var server = await TestServer.StartAsync(_modules.Register, "--TrustedProxy", proxy);

        Assert.Equal(HttpStatusCode.TooManyRequests, await LastLoginAsync(server, i => $"203.0.113.{i}"));
    }

    /// <summary>Sends one login more than one address may.</summary>
    private static async Task<HttpStatusCode> LastLoginAsync(TestServer server, Func<int, string> forwardedFor)
    {
        var status = HttpStatusCode.OK;
        for (var i = 0; i <= LoginLimit.RequestsPerMinute; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, ApiRoutes.GuestLogin);
            request.Content = JsonContent.Create(new GuestLoginRequest(Guid.NewGuid(), "secret"), options: ContractsJson.Options);
            request.Headers.Add("X-Forwarded-For", forwardedFor(i));
            status = (await server.Http.SendAsync(request)).StatusCode;
        }
        return status;
    }

    [Fact]
    public async Task Unsupported_version_is_rejected()
    {
        var response = await PostAsync(ApiRoutes.Refresh, new RefreshTokenRequest("r") { Version = ProtocolVersion.Current + 1 });

        await response.AssertErrorAsync(HttpStatusCode.BadRequest, ErrorCode.UnsupportedVersion);
        Assert.Empty(_modules.Calls);
    }

    [Fact]
    public async Task Exception_does_not_leak_its_details()
    {
        _modules.Exception = new InvalidOperationException("secret detail");

        var response = await PostAsync(ApiRoutes.Refresh, new RefreshTokenRequest("r"));

        await response.AssertErrorAsync(HttpStatusCode.InternalServerError, ErrorCode.Unknown);
        Assert.DoesNotContain("secret detail", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_address_returns_an_error_response()
    {
        var response = await _server.SendAsync(HttpMethod.Get, "/nothing", TestServer.Token(_player));

        await response.AssertErrorAsync(HttpStatusCode.NotFound, ErrorCode.InvalidRequest);
    }

    private Task<HttpResponseMessage> PostAsync<T>(string route, T body) =>
        _server.SendAsync(HttpMethod.Post, route, body: Json(body));

    private static JsonContent Json<T>(T body) => JsonContent.Create(body, options: ContractsJson.Options);
}
