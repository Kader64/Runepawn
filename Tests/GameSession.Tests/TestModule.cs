using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>The module as the Host runs it, with a clock moved by the test and fakes in place of other modules.</summary>
internal sealed class TestModule : IPlayerNotifier, IServerEventBus, IPlayerDirectory, IRandomness, IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private TestModule(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new("ConnectionStrings:Runepawn", connectionString)]).Build());
        // Registered as instances, because the container would dispose what a factory returns.
        services.AddSingleton<TimeProvider>(_ => Clock);
        services.AddSingleton<IRandomness>(this);
        services.AddSingleton<IPlayerNotifier>(this);
        services.AddSingleton<IServerEventBus>(this);
        services.AddSingleton<IGameRules>(_ => Rules);
        services.AddSingleton<IBotPlayer>(_ => Bot);
        services.AddSingleton<IPlayerDirectory>(this);
        services.AddScoped<ILoadoutService>(_ => new FakeLoadouts(this));
        services.AddGameSession();
        _services = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);
    public FakeRules Rules { get; } = new();
    public FakeBot Bot { get; } = new();

    /// <summary>The next dice rolls. When empty, every roll is 1.</summary>
    public Queue<int> Dice { get; } = new();
    public int StartingSeat { get; set; }

    public ConcurrentQueue<(PlayerId Player, ServerMessage Message)> Sent { get; } = new();
    public ConcurrentQueue<IServerEvent> Published { get; } = new();
    public Func<PlayerId, Task> OnSend { get; set; } = _ => Task.CompletedTask;
    public HashSet<PlayerId> PlayersWithoutLoadout { get; } = [];
    public HashSet<PlayerId> UnknownPlayers { get; } = [];

    public IGameSessionService Service => _services.GetRequiredService<IGameSessionService>();

    public IMatchArchive Archive => _services.GetRequiredService<IMatchArchive>();

    public static async Task<TestModule> StartAsync(string connectionString)
    {
        var module = new TestModule(connectionString);
        foreach (var hosted in module._services.GetServices<IHostedService>()) await hosted.StartAsync(default);
        return module;
    }

    /// <summary>Announces paired players, like Matchmaking.</summary>
    public async Task FindMatchAsync(MatchFound found)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IServerEventHandler<MatchFound>>().HandleAsync(found, default);
    }

    /// <summary>Waits for work that the module does after the call returned, such as saving the result.</summary>
    public async Task<TEvent> WaitForAsync<TEvent>() where TEvent : IServerEvent
    {
        for (var i = 0; i < 1000; i++)
        {
            if (Published.OfType<TEvent>().FirstOrDefault() is { } published) return published;
            await Task.Delay(10);
        }
        throw new TimeoutException($"{typeof(TEvent).Name} was not published.");
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    int IRandomness.Next(int min, int max) => (min, max) switch
    {
        (1, 6) => Dice.TryDequeue(out var roll) ? roll : 1,
        (0, 1) => StartingSeat,
        _ => min,
    };

    Task IPlayerNotifier.SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken)
    {
        Sent.Enqueue((player, message));
        return OnSend(player);
    }

    Task IServerEventBus.PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken)
    {
        Published.Enqueue(serverEvent);
        return Task.CompletedTask;
    }

    Task<PlayerSummary?> IPlayerDirectory.FindAsync(PlayerId player, CancellationToken cancellationToken) =>
        Task.FromResult(UnknownPlayers.Contains(player) ? null : new PlayerSummary(player, "Guest"));

    private sealed class FakeLoadouts(TestModule module) : ILoadoutService
    {
        public Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken) =>
            Task.FromResult(module.PlayersWithoutLoadout.Contains(player)
                ? Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete)
                : Result<MatchLoadout>.Ok(new MatchLoadout([], new CommanderDefinition(Commanders.Oracle, "", "", null))));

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

/// <summary>One match with A on seat 0, B on seat 1 and in some tests C on seat 2. The bots of a test sit after the players.</summary>
internal sealed class TestMatch(TestModule module)
{
    public MatchId Id { get; } = MatchId.New();
    public PlayerId A { get; } = PlayerId.New();
    public PlayerId B { get; } = PlayerId.New();
    public PlayerId C { get; } = PlayerId.New();
    private int PlayerCount { get; init; } = 2;
    private int Bots { get; init; }

    public static async Task<TestMatch> CreateAsync(TestModule module, int players = 2, int bots = 0)
    {
        var match = new TestMatch(module) { PlayerCount = players, Bots = bots };
        await module.FindMatchAsync(match.Found);
        return match;
    }

    /// <summary>All players have joined and A is asked for the first decision.</summary>
    public static async Task<TestMatch> StartAsync(TestModule module, int players = 2, int bots = 0)
    {
        var match = await CreateAsync(module, players, bots);
        foreach (var player in match.Found.Players) Assert.Null(await match.JoinAsync(player));
        return match;
    }

    public MatchFound Found => new(Id, [.. new[] { A, B, C }.Take(PlayerCount)],
        Bots > 0 ? GameMode.BotMatch : PlayerCount > 2 ? GameMode.FourPlayers : GameMode.Duel1v1, Bots);

    public IReadOnlyList<ServerMessage> SentTo(PlayerId player) =>
        [.. module.Sent.Where(sent => sent.Player == player).Select(sent => sent.Message)];

    public IReadOnlyList<T> SentTo<T>(PlayerId player) => [.. SentTo(player).OfType<T>()];

    public IReadOnlyList<GameEvent> EventsOf(PlayerId player) => [.. SentTo<MatchUpdate>(player).SelectMany(u => u.Events)];

    /// <summary>What the player was last asked for, <c>null</c> when they are not to decide.</summary>
    public ActionPrompt? PromptOf(PlayerId player) => SentTo(player).Select(message => message switch
    {
        MatchUpdate update => (true, update.Prompt),
        MatchSnapshot snapshot => (true, snapshot.Prompt),
        _ => (false, null),
    }).Last(m => m.Item1).Prompt;

    // The calls return the error code or null on success.

    public async Task<ErrorCode?> JoinAsync(PlayerId player) =>
        (await module.Service.JoinMatchAsync(player, new JoinMatchRequest(Id))).Error?.Code;

    public async Task<ErrorCode?> ConfirmAsync(PlayerId player) =>
        (await module.Service.ConfirmPresenceAsync(player, new ConfirmPresenceRequest(Id))).Error?.Code;

    public async Task<ErrorCode?> LeaveAsync(PlayerId player) =>
        (await module.Service.LeaveMatchAsync(player, new LeaveMatchRequest(Id))).Error?.Code;

    public async Task<ErrorCode?> SubmitAsync(PlayerId player, long number, GameAction action) =>
        (await module.Service.SubmitActionAsync(player, new SubmitActionRequest(Id, number, action))).Error?.Code;

    /// <summary>Answers the current prompt.</summary>
    public async Task ActAsync(PlayerId player, params GameAction[] actions)
    {
        foreach (var action in actions)
            Assert.Null(await SubmitAsync(player, PromptOf(player)!.ActionNumber, action));
    }

    /// <summary>Rolls, moves the first pawn and ends the turn.</summary>
    public Task PlayTurnAsync(PlayerId player) =>
        ActAsync(player, new RollDice(), new MovePawn(new PawnRef(player == A ? 0 : 1, 0)), new EndTurn());

    public void Pass(double seconds) => module.Clock.Advance(TimeSpan.FromSeconds(seconds));
}
