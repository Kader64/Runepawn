using Microsoft.AspNetCore.SignalR.Client;
using Runepawn.Contracts.Common;
using Xunit;

namespace Runepawn.Server.Host.Tests;

public sealed class KeepAliveTests
{
    [Fact]
    public async Task Idle_connection_gets_a_ping_often_enough_for_a_short_client_timeout()
    {
        await using var server = await TestServer.StartAsync();
        await using var connection = server.CreateConnection(TestServer.Token(PlayerId.New()));
        connection.ServerTimeout = TimeSpan.FromSeconds(8);
        var closed = new TaskCompletionSource();
        connection.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
        await connection.StartAsync();

        // Longer than the timeout, so only a ping can keep the connection open.
        await Task.WhenAny(closed.Task, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.Equal(HubConnectionState.Connected, connection.State);
    }
}
