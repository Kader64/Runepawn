using Runepawn.Client.App.Diagnostics;
using Xunit;

namespace Runepawn.Client.Tests.App;

public sealed class ConnectionProbeTests
{
    [Fact]
    public async Task All_steps_pass_against_a_real_SignalR_server()
    {
        await using var server = ProbeServer.ProbeServer.Create("http://127.0.0.1:0");
        await server.StartAsync();

        var results = await ConnectionProbe.RunAsync(new Uri(server.Urls.First())).ToListAsync();

        Assert.Equal(Enum.GetValues<ProbeStep>(), results.Select(result => result.Step));
        Assert.All(results, result => Assert.True(result.Passed, result.ToString()));
        Assert.Equal("SearchStarted", results[^1].Detail);
    }

    [Fact]
    public async Task Missing_server_is_reported_and_does_not_throw()
    {
        // Port 1 is never open on a developer machine.
        var results = await ConnectionProbe.RunAsync(new Uri("http://127.0.0.1:1")).ToListAsync();

        Assert.Equal(3, results.Count);
        Assert.All(results, result => Assert.False(result.Passed));
    }
}
