using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.Tests.ProfileView;

/// <summary>A server in memory with one player. Also used by <c>Tests/Client.Tests</c>.</summary>
internal sealed class FakeServer : IProfileClient, ILoadoutClient, IEconomyClient
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Now;

    private static readonly PawnTypeId[] Barbarians = [PawnTypes.Wolf, PawnTypes.Trapper, PawnTypes.Berserker];
    private static readonly PawnTypeId[] Mythical = [PawnTypes.Snowman, PawnTypes.Siren, PawnTypes.Inferno, PawnTypes.Phoenix];

    public static readonly StatisticsResponse Played = new(
        [
            new(GameMode.Duel1v1, 31, 17, 1, 5, []),
            new(GameMode.FourPlayers, 20, 9, 2, 4, [9, 5, 4, 2]),
            new(GameMode.Friends, 8, 3, 0, 2, []),
            new(GameMode.BotMatch, 12, 11, 7, 7, []),
        ],
        new BoardStatistics(164, 121, 139),
        new FavoritePawn(PawnTypes.Trapper, 31, 48), new FavoritePawn(PawnTypes.Phoenix, 14, 64), new FavoriteCommander(Commanders.Oracle, 40),
        [
            new(GameMode.FourPlayers, 0, 1, 1440, Now, 250), new(GameMode.Duel1v1, 0, 2, 540, Now, 60),
            new(GameMode.Duel1v1, 0, 1, 480, Now.AddDays(-1), 100), new(GameMode.BotMatch, 2, 1, 720, Now.AddDays(-1), 0),
            new(GameMode.Friends, 1, 3, 1260, Now.AddDays(-3), 0), new(GameMode.BotMatch, 1, null, 1260, Now.AddDays(-86), null),
        ]);

    /// <summary>A player who has just joined.</summary>
    public static readonly StatisticsResponse None = new(
        [new(GameMode.Duel1v1, 0, 0, 0, 0, []), new(GameMode.FourPlayers, 0, 0, 0, 0, [0, 0, 0, 0]), new(GameMode.BotMatch, 0, 0, 0, 0, [])],
        new BoardStatistics(0, 0, 0), null, null, null, []);

    public StatisticsResponse Statistics { get; set; } = Played;
    public ProfileResponse Profile { get; set; } = new("Kader", new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero), 0);
    public PlayerLevel Level { get; set; } = new(7, 340, 600);
    /// <summary>When set, every reading fails with this code.</summary>
    public ErrorCode? Failure { get; set; }
    /// <summary>When set, the change of the name is refused.</summary>
    public Error? Refusal { get; set; }
    public List<string> Names { get; } = [];

    public Task<Result<ProfileResponse>> GetProfileAsync(CancellationToken cancellationToken = default) => Reply(Profile);
    public Task<Result<StatisticsResponse>> GetStatisticsAsync(CancellationToken cancellationToken = default) => Reply(Statistics);

    public Task<Result<ProfileResponse>> ChangeNameAsync(string name, CancellationToken cancellationToken = default)
    {
        Names.Add(name);
        if (Refusal is { } error) return Task.FromResult(Result<ProfileResponse>.Fail(error));
        Profile = Profile with { DisplayName = name, NameChangeInMs = (int)TimeSpan.FromHours(24).TotalMilliseconds };
        return Reply(Profile);
    }

    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) => Reply(new WalletResponse(new Wallet(0, 0), Level));

    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) => Reply(new CatalogResponse(
        [.. Barbarians.Concat(Mythical).Select(id => new PawnDefinition(id, $"pawn.{id}.name", new AbilityDefinition(Abilities.Scent, "", "", AbilityKind.Passive, null, null)))],
        [new(Commanders.Oracle, "commander.oracle.name", "", null, 3), new(Commanders.Herald, "commander.herald.name", "", null)],
        [new(new PawnSetId("barbarians"), "", "#e4505c", Barbarians, []), new(new PawnSetId("mythical"), "", "#3fae6e", Mythical, [])]));

    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) =>
        Reply(new CollectionResponse([.. Barbarians, PawnTypes.Phoenix], [Commanders.Oracle]));

    public Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    private Task<Result<T>> Reply<T>(T value) where T : class => Task.FromResult(Failure is { } code ? Result<T>.Fail(code) : Result<T>.Ok(value));
}
