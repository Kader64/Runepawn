using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Network;
using Runepawn.Contracts.Client;
using Xunit;

namespace Runepawn.Client.Tests.Network;

/// <summary>The whole Network module against a <see cref="FakeServer"/>, with short waits.</summary>
internal sealed class NetworkFixture : IAsyncDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("runepawn-network-").FullName;
    private ServiceProvider _services;

    private NetworkFixture(FakeServer server)
    {
        Server = server;
        _services = CreateServices();
    }

    public FakeServer Server { get; }
    public RecordingBus Bus { get; private set; } = new();
    public string AccountFile => Path.Combine(_folder, "account.json");

    public ISessionClient Session => _services.GetRequiredService<ISessionClient>();
    public ILoadoutClient Loadout => _services.GetRequiredService<ILoadoutClient>();
    public IProfileClient Profile => _services.GetRequiredService<IProfileClient>();
    public IRoomClient Rooms => _services.GetRequiredService<IRoomClient>();
    public IMatchmakingClient Matchmaking => _services.GetRequiredService<IMatchmakingClient>();
    public IMatchClient Match => _services.GetRequiredService<IMatchClient>();

    public static async Task<NetworkFixture> CreateAsync() => new(await FakeServer.CreateAsync());

    public static async Task<NetworkFixture> CreateLoggedInAsync()
    {
        var fixture = await CreateAsync();
        Assert.True((await fixture.Session.LoginAsGuestAsync()).IsSuccess);
        // The connection opens in the background and could use up an answer that a test prepares.
        await fixture.Bus.WaitForStateAsync(ConnectionState.Connected);
        return fixture;
    }

    /// <summary>Like closing the app and starting it again: only the file survives.</summary>
    public async Task RestartClientAsync()
    {
        await _services.DisposeAsync();
        Bus = new RecordingBus();
        _services = CreateServices();
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await Server.DisposeAsync();
        Directory.Delete(_folder, recursive: true);
    }

    private ServiceProvider CreateServices() => new ServiceCollection()
        .AddSingleton<IClientEventBus>(Bus)
        .AddNetwork(() => new NetworkOptions
        {
            ServerUrl = Server.Url,
            AccountFile = AccountFile,
            CallTimeout = TimeSpan.FromSeconds(2),
            ServerTimeout = TimeSpan.FromSeconds(3),
            LogoutTimeout = TimeSpan.FromSeconds(1),
            ReconnectDelays = [TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)],
        })
        .BuildServiceProvider();
}

internal sealed class RecordingBus : IClientEventBus
{
    private readonly Lock _lock = new();
    private readonly List<IClientEvent> _events = [];

    public IReadOnlyList<IClientEvent> Events
    {
        get { lock (_lock) return [.. _events]; }
    }

    public IReadOnlyList<ConnectionState> States => [.. Events.OfType<ConnectionStateChanged>().Select(e => e.State)];

    public void Publish(IClientEvent clientEvent)
    {
        lock (_lock) _events.Add(clientEvent);
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent => throw new NotSupportedException();

    public Task WaitForAsync<TEvent>(int count = 1) where TEvent : IClientEvent =>
        Eventually.TrueAsync(() => Events.OfType<TEvent>().Count() >= count, $"{count} x {typeof(TEvent).Name}");

    public Task WaitForStateAsync(ConnectionState state) =>
        Eventually.TrueAsync(() => States.LastOrDefault() == state, $"state {state}");
}

internal static class Eventually
{
    public static async Task TrueAsync(Func<bool> condition, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, $"Timed out waiting for {what}.");
            await Task.Delay(10);
        }
    }
}
