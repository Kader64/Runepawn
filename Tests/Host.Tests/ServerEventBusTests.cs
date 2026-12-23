using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Server;
using Xunit;

namespace Runepawn.Server.Host.Tests;

public sealed class ServerEventBusTests
{
    private static readonly PlayerRegistered Event = new(PlayerId.New());

    [Fact]
    public async Task Publish_waits_for_every_handler_even_when_one_fails()
    {
        var handled = new List<string>();
        await using var services = Build(
            new Handler(async () => { await Task.Delay(50); handled.Add("first"); }),
            new Handler(() => throw new InvalidOperationException()),
            new Handler(() => { handled.Add("third"); return Task.CompletedTask; }));

        await services.GetRequiredService<IServerEventBus>().PublishAsync(Event);

        Assert.Equal(["first", "third"], handled);
    }

    [Fact]
    public async Task Publish_without_handlers_succeeds()
    {
        await using var services = Build();

        await services.GetRequiredService<IServerEventBus>().PublishAsync(Event);
    }

    [Fact]
    public async Task Publishing_through_a_base_type_is_reported()
    {
        await using var services = Build();

        await Assert.ThrowsAsync<ArgumentException>(
            () => services.GetRequiredService<IServerEventBus>().PublishAsync<IServerEvent>(Event));
    }

    private static ServiceProvider Build(params Handler[] handlers)
    {
        var services = new ServiceCollection().AddLogging().AddSingleton<IServerEventBus, Events.ServerEventBus>();
        foreach (var handler in handlers) services.AddSingleton<IServerEventHandler<PlayerRegistered>>(handler);
        return services.BuildServiceProvider();
    }

    private sealed class Handler(Func<Task> handle) : IServerEventHandler<PlayerRegistered>
    {
        public Task HandleAsync(PlayerRegistered serverEvent, CancellationToken cancellationToken) => handle();
    }
}
