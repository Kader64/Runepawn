using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Contracts.Statistics;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Statistics.Tests;

/// <summary>The module as the Host starts it, on a real database, with a fake archive.</summary>
public sealed class StatisticsTests(Database database) : IClassFixture<Database>, IMatchArchive
{
    private static readonly DateTimeOffset Start = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly PlayerId _a = PlayerId.New();
    private readonly PlayerId _b = PlayerId.New();
    private readonly List<SavedMatch> _archive = [];
    private int _matches;

    [Fact]
    public async Task Player_without_matches_has_zeros()
    {
        await using var services = await StartAsync();

        var statistics = await GetAsync(services, _a);

        Assert.Equal(Enum.GetValues<GameMode>(), statistics.Modes.Select(mode => mode.Mode));
        Assert.All(statistics.Modes, mode => Assert.Equal((0, 0, 0, 0), (mode.Played, mode.Won, mode.Streak, mode.BestStreak)));
        Assert.Equal(new BoardStatistics(0, 0, 0), statistics.Board);
        Assert.Null(statistics.MostPlayedPawn);
        Assert.Null(statistics.BestPawn);
        Assert.Null(statistics.MostPlayedCommander);
        Assert.Empty(statistics.Recent);
    }

    [Fact]
    public async Task Modes_are_counted_separately_and_repeated_events_once()
    {
        await using var services = await StartAsync();
        var (c, d) = (PlayerId.New(), PlayerId.New());
        MatchCompleted[] matches =
        [
            Match(GameMode.Duel1v1, [_a, _b]), Match(GameMode.Duel1v1, [_a, _b]), Match(GameMode.Duel1v1, [_b, _a]),
            Match(GameMode.Duel1v1, [_a, _b]), Match(GameMode.FourPlayers, [_b, c, _a, d]), Match(GameMode.BotMatch, [_a, null, null]),
            Match(GameMode.Friends, [_a, _b, null]), Match(GameMode.Duel1v1, []) with { Players = [_a, _b], Reason = MatchEndReason.Aborted },
        ];
        await PublishAsync(services, new MatchPaid(matches[5].Match, _a, 25));
        foreach (var match in matches.Append(matches[0])) await PublishAsync(services, match);

        var statistics = await GetAsync(services, _a);

        Assert.Equal([(4, 3, 1, 2), (1, 0, 0, 0), (1, 1, 1, 1), (1, 1, 1, 1)],
            statistics.Modes.Select(mode => (mode.Played, mode.Won, mode.Streak, mode.BestStreak)));
        Assert.Equal([0, 0, 1, 0], statistics.Modes[1].Places);
        // Every player captured 3, lost 2 and brought 1 home in each match. Those against bots and with friends do not count.
        Assert.Equal(new BoardStatistics(15, 10, 5), statistics.Board);
        Assert.Equal(7, statistics.Recent.Count);
        Assert.Equal(new PlayedMatch(GameMode.Friends, 1, 1, 600, matches[6].EndedAt, null), statistics.Recent[0]);
        Assert.Equal(new PlayedMatch(GameMode.BotMatch, 2, 1, 600, matches[5].EndedAt, 25), statistics.Recent[1]);
        Assert.Equal(new PlayedMatch(GameMode.FourPlayers, 0, 3, 600, matches[4].EndedAt, null), statistics.Recent[2]);
    }

    [Fact]
    public async Task Forfeited_match_is_lost_even_if_the_bot_won_it()
    {
        await using var services = await StartAsync();

        await PublishAsync(services, Match(GameMode.Duel1v1, [_a, _b]) with { Forfeited = [_a] });

        var statistics = await GetAsync(services, _a);
        Assert.Equal((1, 0), (statistics.Modes[0].Played, statistics.Modes[0].Won));
        Assert.Equal(2, statistics.Recent[0].Place);
    }

    [Fact]
    public async Task Favorites_come_from_matches_against_players_and_the_best_pawn_needs_ten()
    {
        await using var services = await StartAsync();
        for (var i = 0; i < 10; i++)
            await PublishAsync(services, Match(GameMode.Duel1v1, i < 6 ? [_a, _b] : [_b, _a], PawnTypes.Wolf, i < 9 ? PawnTypes.Wizard : PawnTypes.Siren));
        for (var i = 0; i < 12; i++) await PublishAsync(services, Match(GameMode.BotMatch, [_a, null], PawnTypes.Jester));

        var statistics = await GetAsync(services, _a);

        Assert.Equal(new FavoritePawn(PawnTypes.Wolf, 10, 60), statistics.MostPlayedPawn);
        // The wizard won more often, but in 9 matches.
        Assert.Equal(PawnTypes.Wolf, statistics.BestPawn!.Pawn);
        Assert.Equal(new FavoriteCommander(Commanders.Oracle, 10), statistics.MostPlayedCommander);
        Assert.Equal(10, statistics.Recent.Count);
    }

    [Fact]
    public async Task Old_matches_are_taken_over_once()
    {
        await using var own = new OwnDatabase();
        await own.Database.InitializeAsync();
        _archive.AddRange(
        [
            new(MatchId.New(), GameMode.Duel1v1, [_a, _b], _b, [], Start, Start.AddMinutes(8)),
            new(MatchId.New(), GameMode.FourPlayers, [_a, _b], _b, [], Start, Start.AddMinutes(9)),
            new(MatchId.New(), GameMode.BotMatch, [_a], null, [null, _a], Start, Start.AddMinutes(10)),
        ]);
        await using (await StartAsync(own.Database)) { }
        _archive.Add(new(MatchId.New(), GameMode.Duel1v1, [_a, _b], _a, [_a, _b], Start, Start.AddMinutes(11)));
        await using var services = await StartAsync(own.Database);

        var statistics = await GetAsync(services, _a);

        Assert.Equal(
            [new(GameMode.BotMatch, 1, 2, 600, Start.AddMinutes(10), null), new(GameMode.FourPlayers, 0, null, 540, Start.AddMinutes(9), null),
             new PlayedMatch(GameMode.Duel1v1, 0, 2, 480, Start.AddMinutes(8), null)],
            statistics.Recent);
        Assert.Null(statistics.MostPlayedPawn);
    }

    public async IAsyncEnumerable<SavedMatch> GetMatchesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        foreach (var match in _archive) yield return match;
    }

    /// <summary>Every match is a minute later than the one before.</summary>
    private MatchCompleted Match(GameMode mode, PlayerId?[] places, params PawnTypeId[] pawns)
    {
        PlayerId[] players = [.. places.OfType<PlayerId>()];
        var ended = Start.AddMinutes(_matches++);
        return new MatchCompleted(
            MatchId.New(), players, places.FirstOrDefault(), MatchEndReason.AllPawnsHome, ended, places, [], mode, ended.AddMinutes(-10), 30,
            [.. players.Select(player => new PlayerResult(player, Commanders.Oracle, pawns, 3, 2, 1))]);
    }

    private Task<ServiceProvider> StartAsync() => StartAsync(database);

    private async Task<ServiceProvider> StartAsync(Database on)
    {
        var services = new ServiceCollection().AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection([new("ConnectionStrings:Runepawn", on.ConnectionString)]).Build())
            .AddSingleton<IMatchArchive>(this).AddStatistics()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var hosted = services.GetServices<IHostedService>().ToArray();
        foreach (var service in hosted) await service.StartAsync(default);
        foreach (var service in hosted.OfType<IHostedLifecycleService>()) await service.StartedAsync(default);
        return services;
    }

    private static async Task PublishAsync<TEvent>(ServiceProvider services, TEvent serverEvent) where TEvent : IServerEvent
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IServerEventHandler<TEvent>>().HandleAsync(serverEvent, default);
    }

    private static async Task<StatisticsResponse> GetAsync(ServiceProvider services, PlayerId player) =>
        (await services.GetRequiredService<IStatisticsService>().GetStatisticsAsync(player)).Value!;

    private sealed class OwnDatabase : IAsyncDisposable
    {
        public Database Database { get; } = new();
        public async ValueTask DisposeAsync() => await Database.DisposeAsync();
    }
}
