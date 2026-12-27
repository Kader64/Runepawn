using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Loadout.Tests;

/// <summary>The module as the Host sees it: registered by <c>AddLoadout</c>, on a real database.</summary>
public sealed class LoadoutServiceTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private static readonly PawnTypeId[] StarterPawns = [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Snowman];

    /// <summary>The starter pawns in another order than the first loadout.</summary>
    private static readonly PlayerLoadout Other = new(
        [PawnTypes.Snowman, PawnTypes.Poisoner, PawnTypes.Wizard, PawnTypes.Wolf], Commanders.Oracle);

    private readonly PlayerId _player = PlayerId.New();
    private ServiceProvider _services = null!;

    private ILoadoutService Loadouts => _services.GetRequiredService<ILoadoutService>();

    public async Task InitializeAsync() => _services = await StartModuleAsync();
    public async Task DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public void Bots_get_different_loadouts_that_can_be_played()
    {
        var loadouts = Enumerable.Range(0, 50).Select(_ => Loadouts.CreateBotLoadout()).ToList();

        Assert.All(loadouts, loadout => Assert.Equal(4, loadout.Pawns.DistinctBy(pawn => pawn.Id).Count()));
        Assert.Equal(PawnTypes.All.ToHashSet(), loadouts.SelectMany(loadout => loadout.Pawns).Select(pawn => pawn.Id).ToHashSet());
    }

    [Fact]
    public async Task New_player_owns_the_starter_content_and_can_play_at_once()
    {
        await RegisterAsync();

        var collection = (await Loadouts.GetCollectionAsync(_player)).Value!;
        var match = (await Loadouts.GetMatchLoadoutAsync(_player)).Value!;

        Assert.Equal(StarterPawns, collection.Pawns);
        Assert.Equal([Commanders.Oracle], collection.Commanders);
        Assert.Equal(4, match.Pawns.Distinct().Count());
        Assert.Equal(Commanders.Oracle, match.Commander.Id);
    }

    [Fact]
    public async Task Player_whose_registration_was_lost_gets_the_starter_content()
    {
        Assert.True((await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other))).IsSuccess);

        Assert.Equal(Other.Pawns, await SavedPawnsAsync());
        Assert.Equal(StarterPawns, (await Loadouts.GetCollectionAsync(_player)).Value!.Pawns);
    }

    [Fact]
    public async Task Repeated_registration_keeps_the_saved_loadout()
    {
        await RegisterAsync();
        await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other));

        await RegisterAsync();

        Assert.Equal(Other.Pawns, await SavedPawnsAsync());
    }

    [Fact]
    public async Task Registration_may_arrive_many_times_at_once()
    {
        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => RegisterAsync()));

        Assert.Equal(StarterPawns, (await Loadouts.GetCollectionAsync(_player)).Value!.Pawns);
    }

    [Fact]
    public async Task Saved_loadout_survives_a_restart_in_the_same_order()
    {
        await RegisterAsync();
        var saved = await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other));
        Assert.Equal(Other.Pawns, saved.Value!.Loadout.Pawns);

        await _services.DisposeAsync();
        _services = await StartModuleAsync();

        Assert.Equal(Other.Pawns, await SavedPawnsAsync());
        var match = (await Loadouts.GetMatchLoadoutAsync(_player)).Value!;
        Assert.Equal(Other.Pawns, match.Pawns.Select(p => p.Id));
        Assert.Equal(Abilities.Snowball, match.Pawns[0].Ability.Id);
    }

    [Fact]
    public async Task Existing_player_gets_new_starter_content_after_a_restart()
    {
        await RegisterAsync();
        await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other));
        await database.ExecuteAsync($"DELETE FROM loadout.owned_pawns WHERE player_id = '{_player}' AND pawn = 'snowman'");

        await _services.DisposeAsync();
        _services = await StartModuleAsync();

        Assert.Equal(StarterPawns, (await Loadouts.GetCollectionAsync(_player)).Value!.Pawns);
        Assert.Equal(Other.Pawns, await SavedPawnsAsync());
    }

    [Fact]
    public async Task Granted_items_are_owned_and_a_repeat_changes_nothing()
    {
        await RegisterAsync();

        for (var i = 0; i < 2; i++) await Loadouts.GrantAsync(_player, [PawnTypes.Siren, PawnTypes.Wolf], [Commanders.Herald]);

        var collection = (await Loadouts.GetCollectionAsync(_player)).Value!;
        Assert.Equal(StarterPawns.Append(PawnTypes.Siren).ToHashSet(), collection.Pawns.ToHashSet());
        Assert.Equal(Commanders.All, collection.Commanders);
    }

    /// <summary>Accounts from the time when a new player got every pawn.</summary>
    [Fact]
    public async Task Player_keeps_pawns_that_left_the_starter_content()
    {
        await RegisterAsync();
        await Loadouts.GrantAsync(_player, PawnTypes.All, Commanders.All);

        await _services.DisposeAsync();
        _services = await StartModuleAsync();
        await RegisterAsync();

        var collection = (await Loadouts.GetCollectionAsync(_player)).Value!;
        Assert.Equal(PawnTypes.All, collection.Pawns);
        Assert.Equal(Commanders.All, collection.Commanders);
    }

    [Fact]
    public async Task Unknown_item_is_not_granted() =>
        await Assert.ThrowsAsync<ArgumentException>(() => Loadouts.GrantAsync(_player, [new PawnTypeId("dragon")], []));

    [Fact]
    public async Task Players_do_not_share_loadouts()
    {
        await RegisterAsync();
        var before = await SavedPawnsAsync();

        await Loadouts.SaveLoadoutAsync(PlayerId.New(), new SaveLoadoutRequest(Other));

        Assert.Equal(before, await SavedPawnsAsync());
    }

    public static TheoryData<string[], string?, ErrorCode> InvalidLoadouts => new()
    {
        { ["wolf", "snowman", "wizard", "poisoner", "assassin"], "oracle", ErrorCode.InvalidRequest },
        { ["wolf", "snowman", "wizard", "wolf"], "oracle", ErrorCode.LoadoutDuplicatePawn },
        { ["wolf", "wolf"], null, ErrorCode.LoadoutDuplicatePawn },
        { ["dragon"], "oracle", ErrorCode.PawnNotOwned },
        { ["wolf", "snowman", "wizard", "dragon"], "oracle", ErrorCode.PawnNotOwned },
        { ["wolf", "snowman", "wizard", "poisoner"], "king", ErrorCode.CommanderNotOwned },
    };

    [Theory]
    [MemberData(nameof(InvalidLoadouts))]
    public async Task Invalid_loadout_is_rejected_and_not_saved(string[] pawns, string? commander, ErrorCode expected)
    {
        await RegisterAsync();
        var before = await SavedPawnsAsync();

        var result = await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(
            new PlayerLoadout([.. pawns.Select(p => new PawnTypeId(p))], commander is null ? null : new CommanderId(commander))));

        Assert.Equal(expected, result.Error?.Code);
        Assert.Equal(before, await SavedPawnsAsync());
    }

    [Theory]
    [InlineData(0, "oracle")]
    [InlineData(3, "oracle")]
    [InlineData(4, null)]
    public async Task Incomplete_loadout_is_kept_but_cannot_enter_a_match(int pawns, string? commander)
    {
        await RegisterAsync();
        var incomplete = new PlayerLoadout([.. Other.Pawns.Take(pawns)], commander is null ? null : new CommanderId(commander));

        Assert.True((await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(incomplete))).IsSuccess);

        var saved = (await Loadouts.GetLoadoutAsync(_player)).Value!.Loadout;
        Assert.Equal(incomplete.Pawns, saved.Pawns);
        Assert.Equal(incomplete.Commander, saved.Commander);
        Assert.Equal(ErrorCode.LoadoutIncomplete, (await Loadouts.GetMatchLoadoutAsync(_player)).Error?.Code);

        await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other));
        Assert.True((await Loadouts.GetMatchLoadoutAsync(_player)).IsSuccess);
    }

    [Fact]
    public async Task Pawn_the_player_does_not_own_is_rejected()
    {
        await RegisterAsync();

        var result = await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other with { Pawns = [PawnTypes.Jester, .. Other.Pawns.Skip(1)] }));

        Assert.Equal(ErrorCode.PawnNotOwned, result.Error?.Code);
        Assert.DoesNotContain(PawnTypes.Jester, (await Loadouts.GetCollectionAsync(_player)).Value!.Pawns);
    }

    [Fact]
    public async Task Saved_loadout_that_is_no_longer_valid_cannot_enter_a_match()
    {
        await RegisterAsync();
        await database.ExecuteAsync($"UPDATE loadout.loadouts SET pawns[1] = 'removed' WHERE player_id = '{_player}'");

        Assert.Equal(ErrorCode.LoadoutIncomplete, (await Loadouts.GetMatchLoadoutAsync(_player)).Error?.Code);
    }

    [Fact]
    public async Task Servers_may_start_together()
    {
        await database.ExecuteAsync("CREATE DATABASE start_together_" + _player.Value.ToString("N"));
        var connection = new Npgsql.NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "start_together_" + _player.Value.ToString("N"),
        }.ConnectionString;
        try
        {
            var servers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => StartModuleAsync(connection)));
            foreach (var server in servers) await server.DisposeAsync();
        }
        finally
        {
            await database.ExecuteAsync($"DROP DATABASE start_together_{_player.Value:N} WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Every_loadout_is_kept_and_the_one_saved_last_plays()
    {
        await RegisterAsync();
        var first = await SavedPawnsAsync();

        var saved = (await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other, 2))).Value!;
        var read = (await Loadouts.GetLoadoutAsync(_player)).Value!;

        Assert.All([saved, read], response =>
        {
            Assert.Equal(2, response.Number);
            Assert.Equal(Other.Pawns, response.Loadout.Pawns);
            Assert.Equal([first, Other.Pawns, first], response.All!.Select(loadout => loadout.Pawns));
        });
        Assert.Equal(Other.Pawns, (await Loadouts.GetMatchLoadoutAsync(_player)).Value!.Pawns.Select(pawn => pawn.Id));
        Assert.Equal(ErrorCode.InvalidRequest, (await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other, 4))).Error?.Code);
    }

    [Fact]
    public async Task Player_from_before_the_loadouts_were_numbered_keeps_theirs()
    {
        await RegisterAsync();
        await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other));
        await _services.DisposeAsync();
        await database.ExecuteAsync("""
            DELETE FROM loadout.loadouts WHERE NOT active;
            ALTER TABLE loadout.loadouts DROP CONSTRAINT loadouts_pkey, DROP COLUMN number, DROP COLUMN active, ADD PRIMARY KEY (player_id), ALTER COLUMN commander SET NOT NULL;
            """);

        _services = await StartModuleAsync();

        var response = (await Loadouts.GetLoadoutAsync(_player)).Value!;
        Assert.Equal(1, response.Number);
        Assert.Equal([Other.Pawns, Other.Pawns, Other.Pawns], response.All!.Select(loadout => loadout.Pawns));
        Assert.True((await Loadouts.SaveLoadoutAsync(_player, new SaveLoadoutRequest(Other with { Commander = null }))).IsSuccess);
    }

    private Task RegisterAsync() =>
        _services.GetRequiredService<IServerEventHandler<PlayerRegistered>>()
            .HandleAsync(new PlayerRegistered(_player), CancellationToken.None);

    private async Task<IReadOnlyList<PawnTypeId>> SavedPawnsAsync() =>
        (await Loadouts.GetLoadoutAsync(_player)).Value!.Loadout.Pawns;

    private async Task<ServiceProvider> StartModuleAsync(string? connectionString = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Runepawn"] = connectionString ?? database.ConnectionString,
        }).Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddLoadout().BuildServiceProvider(validateScopes: true);
        foreach (var hosted in services.GetServices<IHostedService>()) await hosted.StartAsync(CancellationToken.None);
        return services;
    }
}
