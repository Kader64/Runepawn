using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Server;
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
        connection.KeepAliveInterval = TimeSpan.FromSeconds(5);
        var closed = new TaskCompletionSource();
        connection.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
        await connection.StartAsync();

        // Longer than the timeout, so only a ping can keep the connection open.
        await Task.WhenAny(closed.Task, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.Equal(HubConnectionState.Connected, connection.State);
    }

    [Fact]
    public async Task Silent_client_is_announced_as_disconnected_within_a_turn()
    {
        var disconnected = new DisconnectSignal();
        await using var server = await TestServer.StartAsync(
            services => services.AddSingleton<IServerEventHandler<PlayerDisconnected>>(disconnected));
        await using var connection = server.CreateConnection(TestServer.Token(PlayerId.New()));
        // Without pings the server hears nothing, as after a network loss.
        connection.KeepAliveInterval = TimeSpan.FromMinutes(5);
        await connection.StartAsync();

        await disconnected.Received.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }

    private sealed class DisconnectSignal : IServerEventHandler<PlayerDisconnected>
    {
        public TaskCompletionSource Received { get; } = new();

        public Task HandleAsync(PlayerDisconnected serverEvent, CancellationToken cancellationToken)
        {
            Received.TrySetResult();
            return Task.CompletedTask;
        }
    }
}
