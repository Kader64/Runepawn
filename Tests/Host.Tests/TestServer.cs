using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;

namespace Runepawn.Server.Host.Tests;

/// <summary>The real server on a free local port, with fakes in place of modules.</summary>
internal sealed class TestServer : IAsyncDisposable
{
    // Long enough for HS384, so that a test can show that the server refuses that algorithm and not the key.
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private readonly WebApplication _app;

    private TestServer(WebApplication app)
    {
        _app = app;
        Http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public HttpClient Http { get; }
    public IServiceProvider Services => _app.Services;

    public static async Task<TestServer> StartAsync(Action<IServiceCollection>? addModules = null, params string[] settings)
    {
        var app = HostApp.Create(
        [
            "--contentRoot", AppContext.BaseDirectory,
            "--urls", "http://127.0.0.1:0",
            "--Jwt:SigningKey", SigningKey,
            // Nothing listens here, so the database is always unavailable.
            "--ConnectionStrings:Runepawn", "Host=127.0.0.1;Port=1;Username=x;Password=x",
            .. settings,
        ], addModules ?? (_ => { }));
        await app.StartAsync();
        return new TestServer(app);
    }

    public static string Token(
        PlayerId player, string? key = null, string issuer = "runepawn", string audience = "runepawn",
        TimeSpan? expiresIn = null, string? subject = null, string algorithm = SecurityAlgorithms.HmacSha256)
    {
        var expires = DateTime.UtcNow + (expiresIn ?? TimeSpan.FromMinutes(5));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("sub", subject ?? player.ToString())]),
            NotBefore = expires.AddHours(-1),
            IssuedAt = expires.AddHours(-1),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Convert.FromBase64String(key ?? SigningKey)), algorithm),
        });
    }

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null, HttpContent? body = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = body };
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Http.SendAsync(request);
    }

    public HubConnection CreateConnection(string? token) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(Http.BaseAddress!, GameHub.Route), options => options.AccessTokenProvider = () => Task.FromResult(token))
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions))
            .Build();

    public async Task<HubConnection> ConnectAsync(PlayerId player)
    {
        var connection = CreateConnection(Token(player));
        await connection.StartAsync();
        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await _app.DisposeAsync();
    }
}
