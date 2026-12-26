using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking.Tests;

/// <summary>The module as the Host runs it: every call and event has its own scope. Everything else is a fake.</summary>
internal sealed class TestModule : IPlayerNotifier, IServerEventBus, IPlayerDirectory, IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private TestModule(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Runepawn", connectionString)]).Build());
        services.AddSingleton<TimeProvider>(_ => Clock);
        services.AddSingleton<IPlayerNotifier>(_ => this);
        services.AddSingleton<IServerEventBus>(_ => this);
        services.AddSingleton<IPlayerDirectory>(_ => this);
        services.AddScoped<ILoadoutService>(_ => new FakeLoadouts(this));
        services.AddMatchmaking();
        _services = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public static async Task<TestModule> StartAsync(string connectionString)
    {
        var module = new TestModule(connectionString);
        foreach (var hosted in module._services.GetServices<IHostedService>()) await hosted.StartAsync(default);
        return module;
    }

    /// <summary>Answers the loadout check. By default every loadout is ready.</summary>
    public Func<PlayerId, Task<Result<MatchLoadout>>> OnLoadoutCheck { get; set; } =
        _ => Task.FromResult(Result<MatchLoadout>.Ok(new MatchLoadout([], new CommanderDefinition(Commanders.Oracle, "", "", null))));

    /// <summary>Stands in for GameSession.</summary>
    public Func<MatchFound, Task> OnMatchFound { get; set; } = _ => Task.CompletedTask;

    public ConcurrentQueue<MatchFound> Matches { get; } = new();
    public ConcurrentQueue<(PlayerId Player, ServerMessage Message)> Sent { get; } = new();

    public IEnumerable<ServerMessage> SentTo(PlayerId player) => Sent.Where(s => s.Player == player).Select(s => s.Message);

    /// <returns>The error code or <c>null</c> on success.</returns>
    public async Task<ErrorCode?> JoinAsync(PlayerId player, GameMode mode = GameMode.Duel1v1, int bots = 0) =>
        (await TryJoinAsync(player, mode, bots)).Error?.Code;

    public async Task<Result> TryJoinAsync(PlayerId player, GameMode mode = GameMode.Duel1v1, int bots = 0)
    {
        await using var scope = _services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IMatchmakingService>();
        return await service.JoinQueueAsync(player, new JoinQueueRequest(mode, bots));
    }

    public async Task<LeavePenaltyResponse> GetPenaltyAsync(PlayerId player)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMatchmakingService>().GetLeavePenaltyAsync(player);
    }

    /// <returns>The error code or <c>null</c> on success.</returns>
    public async Task<ErrorCode?> StartNowAsync(PlayerId player)
    {
        await using var scope = _services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IMatchmakingService>().StartNowAsync(player)).Error?.Code;
    }

    /// <returns>The error code or <c>null</c> on success.</returns>
    public async Task<ErrorCode?> RoomAsync(Func<IRoomService, Task<Result>> call)
    {
        await using var scope = _services.CreateAsyncScope();
        return (await call(scope.ServiceProvider.GetRequiredService<IRoomService>())).Error?.Code;
    }

    /// <summary>For a match that starts after some time and not within a call.</summary>
    public async Task<MatchFound> WaitForMatchAsync()
    {
        for (var i = 0; i < 500 && Matches.IsEmpty; i++) await Task.Delay(10);
        return Matches.Last();
    }

    /// <returns>The error code or <c>null</c> on success.</returns>
    public async Task<ErrorCode?> LeaveAsync(PlayerId player)
    {
        await using var scope = _services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IMatchmakingService>().LeaveQueueAsync(player)).Error?.Code;
    }

    public async Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken = default)
        where TEvent : IServerEvent
    {
        if (serverEvent is MatchFound found)
        {
            Matches.Enqueue(found);
            await OnMatchFound(found);
            return;
        }

        await using var scope = _services.CreateAsyncScope();
        foreach (var handler in scope.ServiceProvider.GetServices<IServerEventHandler<TEvent>>())
            await handler.HandleAsync(serverEvent, cancellationToken);
    }

    Task IPlayerNotifier.SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken)
    {
        Sent.Enqueue((player, message));
        return Task.CompletedTask;
    }

    /// <summary>The name of a test player, made of their id.</summary>
    public static PlayerSummary Summary(PlayerId player) => new(player, $"Guest {player}");

    Task<PlayerSummary?> IPlayerDirectory.FindAsync(PlayerId player, CancellationToken cancellationToken) =>
        Task.FromResult<PlayerSummary?>(Summary(player));

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private sealed class FakeLoadouts(TestModule module) : ILoadoutService
    {
        public Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken) =>
            module.OnLoadoutCheck(player);

        public MatchLoadout CreateBotLoadout() => new([], new CommanderDefinition(Commanders.Oracle, "", "", null));

        public Task GrantAsync(
            PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<Result<LoadoutResponse>> SaveLoadoutAsync(
            PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
