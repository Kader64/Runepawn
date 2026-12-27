using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Economy.Tests;

/// <summary>The module as the Host sees it, on a real database, with fakes for the other modules and its own numbers.</summary>
internal sealed class TestModule : IPlayerNotifier, IServerEventBus, IAsyncDisposable
{
    /// <summary>Fixed, so that a change of the real balance breaks no test.</summary>
    public const string Balance = """
        {
          "newPlayer": { "crowns": 0, "runes": 0 },
          "prices": {
            "pawns": {
              "jester": { "crowns": 500, "runes": 50 }, "wizard": { "crowns": 500, "runes": 50 },
              "poisoner": { "crowns": 1000, "runes": 100 }, "siren": { "crowns": 1000, "runes": 100 }
            },
            "commanders": { "herald": { "crowns": 1000, "runes": 100 } }
          },
          "shop": { "giftCrowns": 30, "cheaperPawnsPerDay": 2, "cheaperPawnPercent": 20, "wholeSetPercent": 20, "completeSetRunes": 50 },
          "matches": {
            "crownsByPlace": { "2": [80, 40], "4": [200, 130, 90, 60] },
            "pointsByPlace": { "2": [100, 60], "4": [250, 190, 150, 120] }, "firstWinCrowns": 100,
            "againstBots": { "winCrowns": 20, "otherCrowns": 10, "winPoints": 25, "otherPoints": 15, "rewardedPerDay": 2 }
          },
          "levels": { "firstLevelPoints": 200, "morePointsPerLevel": 50, "crowns": 100, "runes": 10, "crownsForLevel": { "2": 300 } }
        }
        """;

    public static readonly PawnSetId First = new("first");
    public static readonly PawnSetId Second = new("second");

    private readonly ServiceProvider _services;

    private TestModule(string connectionString)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Runepawn"] = connectionString,
        }).Build();
        _services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration).AddLogging()
            .AddSingleton<TimeProvider>(Clock).AddSingleton<ILoadoutService>(Loadouts).AddSingleton<IPlayerNotifier>(this).AddSingleton<IServerEventBus>(this)
            .AddEconomy().Replace(ServiceDescriptor.Singleton(EconomyBalance.Parse(Balance)))
            .BuildServiceProvider(validateScopes: true);
    }

    public FakeClock Clock { get; } = new();
    public FakeLoadouts Loadouts { get; } = new();
    public ConcurrentQueue<(PlayerId Player, MatchRewarded Message)> Sent { get; } = new();

    public ConcurrentQueue<IServerEvent> Published { get; } = new();

    public static async Task<TestModule> StartAsync(string connectionString)
    {
        var module = new TestModule(connectionString);
        foreach (var hosted in module._services.GetServices<IHostedService>()) await hosted.StartAsync(CancellationToken.None);
        return module;
    }

    /// <summary>Calls the service in a scope of its own, as the Host does for every request.</summary>
    public async Task<T> CallAsync<T>(Func<IEconomyService, Task<T>> call)
    {
        await using var scope = _services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<IEconomyService>());
    }

    public async Task<ShopResponse> ShopAsync(PlayerId player) => (await CallAsync(economy => economy.GetShopAsync(player))).Value!;

    public async Task CompleteAsync(MatchCompleted match)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IServerEventHandler<MatchCompleted>>().HandleAsync(match, CancellationToken.None);
    }

    /// <summary>Everyone in <paramref name="places"/> is in the match, <c>null</c> is a bot.</summary>
    public static MatchCompleted Match(params PlayerId?[] places) => new(
        MatchId.New(), [.. places.OfType<PlayerId>()], places[0], MatchEndReason.AllPawnsHome, DateTimeOffset.UnixEpoch, places, [],
        GameMode.Duel1v1, DateTimeOffset.UnixEpoch, 1, []);

    public Task SendAsync(PlayerId player, ServerMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Enqueue((player, (MatchRewarded)message));
        return Task.CompletedTask;
    }

    public Task PublishAsync<TEvent>(TEvent serverEvent, CancellationToken cancellationToken = default) where TEvent : IServerEvent
    {
        Published.Enqueue(serverEvent);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    public sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 24, 23, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>
    /// Every player starts with the Wolf and the Oracle. The first set has four pawns, all of them sold but the Wolf. The second
    /// one has two, and the Trapper is not sold.
    /// </summary>
    public sealed class FakeLoadouts : ILoadoutService
    {
        private readonly ConcurrentDictionary<PlayerId, HashSet<string>> _owned = new();

        public bool IsBroken { get; set; }

        public Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken) => Task.FromResult(new CatalogResponse(
            [.. new[] { PawnTypes.Wolf, PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Trapper, PawnTypes.Siren }
                .Select(pawn => new PawnDefinition(pawn, "", new AbilityDefinition(Abilities.Scent, "", "", AbilityKind.Passive, null)))],
            [new CommanderDefinition(Commanders.Oracle, "", "", null), new CommanderDefinition(Commanders.Herald, "", "", null)],
            [
                new PawnSetDefinition(First, "", "#000000", [PawnTypes.Wolf, PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Poisoner], []),
                new PawnSetDefinition(Second, "", "#000000", [PawnTypes.Trapper, PawnTypes.Siren], []),
            ]));

        public Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken)
        {
            var owned = Of(player);
            lock (owned)
                return Task.FromResult(Result<CollectionResponse>.Ok(new CollectionResponse(
                    [.. PawnTypes.All.Where(pawn => owned.Contains(pawn.Value))], [.. Commanders.All.Where(c => owned.Contains(c.Value))])));
        }

        public Task GrantAsync(
            PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken)
        {
            if (IsBroken) throw new InvalidOperationException("The fake is broken.");
            var owned = Of(player);
            lock (owned) owned.UnionWith([.. pawns.Select(pawn => pawn.Value), .. commanders.Select(commander => commander.Value)]);
            return Task.CompletedTask;
        }

        private HashSet<string> Of(PlayerId player) => _owned.GetOrAdd(player, _ => ["wolf", "oracle"]);

        public Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken) => throw new NotSupportedException();
        public MatchLoadout CreateBotLoadout() => throw new NotSupportedException();
    }
}
