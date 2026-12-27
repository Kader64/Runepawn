using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Identity.Tests;

/// <summary>The module as the Host starts it, with a fake event bus and clock.</summary>
internal sealed class TestModule : IAsyncDisposable
{
    public static readonly JwtSettings Jwt = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    };

    private readonly ServiceProvider _services;

    private TestModule(ServiceProvider services) => _services = services;

    public FakeEventBus Events { get; } = new();
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);
    public IIdentityService Identity => _services.GetRequiredService<IIdentityService>();
    public IPlayerDirectory Directory => _services.GetRequiredService<IPlayerDirectory>();

    public static async Task<TestModule> StartAsync(string connectionString)
    {
        var services = new ServiceCollection();
        TestModule module = null!;
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Runepawn", connectionString)]).Build());
        services.Configure<JwtSettings>(jwt =>
            (jwt.Issuer, jwt.Audience, jwt.SigningKey) = (Jwt.Issuer, Jwt.Audience, Jwt.SigningKey));
        services.AddSingleton<IServerEventBus>(_ => module.Events);
        services.AddSingleton<TimeProvider>(_ => module.Clock);
        services.AddIdentity();

        module = new TestModule(services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        foreach (var hosted in module._services.GetServices<IHostedService>()) await hosted.StartAsync(default);
        return module;
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}

internal sealed class FakeEventBus : IServerEventBus
{
    public ConcurrentQueue<PlayerId> Registered { get; } = new();
    /// <summary>Runs while <see cref="PlayerRegistered"/> is being handled.</summary>
    public Func<PlayerId, Task> OnRegistered { get; set; } = _ => Task.CompletedTask;

    public async Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken) where TEvent : IServerEvent
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (serverEvent is not PlayerRegistered { Player: var player }) throw new InvalidOperationException("Unexpected event.");
        Registered.Enqueue(player);
        await OnRegistered(player);
    }
}
