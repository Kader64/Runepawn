using System.Net;
using Microsoft.Extensions.Options;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Server.Host.Tests;

public sealed class StartupTests
{
    [Fact]
    public async Task Server_starts_without_any_module()
    {
        await using var server = await TestServer.StartAsync();

        var response = await server.SendAsync(HttpMethod.Get, ApiRoutes.Catalog, TestServer.Token(PlayerId.New()));

        await response.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, ErrorCode.ServerUnavailable);
    }

    [Fact]
    public async Task Health_needs_no_token_and_reports_a_missing_database()
    {
        await using var server = await TestServer.StartAsync();

        var response = await server.SendAsync(HttpMethod.Get, ApiRoutes.Health);

        await response.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, ErrorCode.ServerUnavailable);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not base64!")]
    [InlineData("c2hvcnQ=")]
    public async Task Weak_signing_key_stops_the_start(string key)
    {
        var failure = await Assert.ThrowsAsync<OptionsValidationException>(
            () => TestServer.StartAsync(null, "--Jwt:SigningKey", key));

        Assert.Contains("Jwt__SigningKey", failure.Message);
    }

    [Fact]
    public async Task Missing_connection_string_stops_the_start() =>
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => TestServer.StartAsync(null, "--ConnectionStrings:Runepawn", ""));
}
