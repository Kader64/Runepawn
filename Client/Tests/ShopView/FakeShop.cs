using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.ShopView;

/// <summary>A small server in memory with the sets and prices of the game. Also used by <c>Tests/Client.Tests</c>.</summary>
internal sealed class FakeShop : ILoadoutClient, IEconomyClient
{
    private static readonly PawnSetDefinition[] SetList =
    [
        new(new PawnSetId("mythical"), "set.mythical.name", "#3fae6e", [PawnTypes.Snowman, PawnTypes.Siren, PawnTypes.Inferno, PawnTypes.Phoenix], []),
        new(new PawnSetId("barbarians"), "set.barbarians.name", "#e4505c", [PawnTypes.Wolf, PawnTypes.Trapper, PawnTypes.Berserker], ["pawn.shaman.name"]),
        new(new PawnSetId("mages"), "set.mages.name", "#3f86f5", [PawnTypes.Wizard, PawnTypes.Alchemist], ["pawn.chronomancer.name", "pawn.runemage.name"]),
        new(new PawnSetId("court"), "set.court.name", "#f2b04a", [PawnTypes.Poisoner, PawnTypes.Jester, PawnTypes.Assassin, PawnTypes.Chivalry], []),
        new(new PawnSetId("doom"), "set.doom.name", "#6b7ea8", [PawnTypes.Famine, PawnTypes.SoulCollector], []),
    ];

    private static readonly PawnDefinition[] PawnList =
    [
        Pawn(PawnTypes.Wolf, Abilities.Scent, AbilityKind.Passive), Pawn(PawnTypes.Jester, Abilities.FoolsImmunity, AbilityKind.Passive),
        Pawn(PawnTypes.Wizard, Abilities.Teleport, AbilityKind.ActiveTurn, 2), Pawn(PawnTypes.Poisoner, Abilities.ToxicShot, AbilityKind.Active, 1),
        Pawn(PawnTypes.Trapper, Abilities.PlaceTrap, AbilityKind.Active, 3), Pawn(PawnTypes.Assassin, Abilities.Backstab, AbilityKind.Active, 1),
        Pawn(PawnTypes.Inferno, Abilities.EternalFlame, AbilityKind.Passive), Pawn(PawnTypes.SoulCollector, Abilities.SoulHarvest, AbilityKind.Passive),
        Pawn(PawnTypes.Chivalry, Abilities.Charge, AbilityKind.ActiveTurn, 1), Pawn(PawnTypes.Famine, Abilities.Starvation, AbilityKind.Home),
        Pawn(PawnTypes.Siren, Abilities.CallOfTheSea, AbilityKind.Passive), Pawn(PawnTypes.Berserker, Abilities.Rage, AbilityKind.Active, 1),
        Pawn(PawnTypes.Snowman, Abilities.Snowball, AbilityKind.Active, null, 3), Pawn(PawnTypes.Phoenix, Abilities.Rebirth, AbilityKind.Passive),
        Pawn(PawnTypes.Alchemist, Abilities.Brew, AbilityKind.Active, null, 3),
    ];

    private static readonly CommanderDefinition[] CommanderList =
    [
        new(Commanders.Oracle, "commander.oracle.name", "commander.oracle.description", null, 3),
        new(Commanders.Herald, "commander.herald.name", "commander.herald.description", null),
    ];

    /// <summary>What a new player starts with.</summary>
    public HashSet<PawnTypeId> OwnedPawns { get; } = [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Snowman, PawnTypes.Poisoner];
    public HashSet<CommanderId> OwnedCommanders { get; } = [Commanders.Oracle];
    public Dictionary<PawnTypeId, int> Crowns { get; } = new()
    {
        [PawnTypes.Trapper] = 500, [PawnTypes.Jester] = 500, [PawnTypes.Berserker] = 1000, [PawnTypes.Alchemist] = 1000, [PawnTypes.Assassin] = 1000,
        [PawnTypes.Chivalry] = 1000, [PawnTypes.Siren] = 1000, [PawnTypes.Inferno] = 1500, [PawnTypes.Phoenix] = 1500, [PawnTypes.Famine] = 1500,
        [PawnTypes.SoulCollector] = 1500,
    };
    public List<PawnTypeId> Today { get; } = [PawnTypes.Alchemist, PawnTypes.Famine];
    public Wallet Wallet { get; set; } = new(1250, 400);
    public int? Gift { get; set; } = 30;
    public int DayEndsInMs { get; set; } = (int)TimeSpan.FromHours(7.5).TotalMilliseconds;

    /// <summary>When set, every call fails with this code.</summary>
    public ErrorCode? Failure { get; set; }
    /// <summary>When set, purchases and the gift fail with this code.</summary>
    public ErrorCode? PurchaseFailure { get; set; }
    /// <summary>When set, a purchase waits for this task.</summary>
    public Task? Gate { get; set; }
    public int Purchases { get; private set; }
    public int ShopReads { get; private set; }

    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) => Reply(new CatalogResponse(PawnList, CommanderList, SetList));

    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) =>
        Reply(new CollectionResponse([.. OwnedPawns], [.. OwnedCommanders]));

    public Task<Result<ShopResponse>> GetShopAsync(CancellationToken cancellationToken = default)
    {
        ShopReads++;
        return Reply(Shop());
    }

    public Task<Result<WalletResponse>> GetWalletAsync(CancellationToken cancellationToken = default) => Reply(new WalletResponse(Wallet, new PlayerLevel(1, 0, 200)));

    public Task<Result<ShopResponse>> BuyPawnAsync(PawnTypeId pawn, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        BuyAsync(currency, amount, currency == Currency.Crowns ? Price(pawn) : Crowns[pawn] / 10, [pawn], null);

    public Task<Result<ShopResponse>> BuyCommanderAsync(CommanderId commander, Currency currency, int amount, CancellationToken cancellationToken = default) =>
        BuyAsync(currency, amount, currency == Currency.Crowns ? 1000 : 100, [], commander);

    public Task<Result<ShopResponse>> BuySetAsync(PawnSetId set, int runes, CancellationToken cancellationToken = default)
    {
        var offer = Shop().Sets.First(offer => offer.Set == set);
        return BuyAsync(Currency.Runes, runes, offer.Runes, offer.Pawns, null);
    }

    public async Task<Result<ShopResponse>> TakeGiftAsync(CancellationToken cancellationToken = default)
    {
        if (Gate is { } gate) await gate;
        if ((Failure ?? PurchaseFailure) is { } code) return Result<ShopResponse>.Fail(code);
        if (Gift is not { } crowns) return Result<ShopResponse>.Fail(ErrorCode.GiftAlreadyTaken);
        (Wallet, Gift) = (Wallet with { Crowns = Wallet.Crowns + crowns }, null);
        return Result<ShopResponse>.Ok(Shop());
    }

    public Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    private int Price(PawnTypeId pawn) => Today.Contains(pawn) ? Crowns[pawn] * 8 / 10 : Crowns[pawn];

    private async Task<Result<ShopResponse>> BuyAsync(Currency currency, int amount, int price, IReadOnlyList<PawnTypeId> pawns, CommanderId? commander)
    {
        Purchases++;
        if (Gate is { } gate) await gate;
        if ((Failure ?? PurchaseFailure) is { } code) return Result<ShopResponse>.Fail(code);
        if (amount != price) return Result<ShopResponse>.Fail(ErrorCode.PriceChanged);
        if (amount > (currency == Currency.Crowns ? Wallet.Crowns : Wallet.Runes)) return Result<ShopResponse>.Fail(ErrorCode.NotEnoughCurrency);

        Wallet = currency == Currency.Crowns ? Wallet with { Crowns = Wallet.Crowns - amount } : Wallet with { Runes = Wallet.Runes - amount };
        OwnedPawns.UnionWith(pawns);
        if (commander is { } id) OwnedCommanders.Add(id);
        if (pawns.Count > 0 && SetList.First(set => set.Pawns.Contains(pawns[0])) is { Pawns.Count: PawnSetDefinition.Size } set && set.Pawns.All(OwnedPawns.Contains))
            Wallet = Wallet with { Runes = Wallet.Runes + 50 };
        return Result<ShopResponse>.Ok(Shop());
    }

    private ShopResponse Shop()
    {
        var offers = Crowns.Keys.Where(pawn => !OwnedPawns.Contains(pawn))
            .Select(pawn => new PawnOffer(pawn, new Price(Price(pawn), Crowns[pawn] / 10), Today.Contains(pawn) ? Crowns[pawn] : null)).ToList();
        var sets = SetList.Select(set => (set.Id, Missing: set.Pawns.Where(pawn => !OwnedPawns.Contains(pawn)).ToList())).Where(set => set.Missing.Count > 1)
            .Select(set => new SetOffer(set.Id, set.Missing, set.Missing.Sum(pawn => Crowns[pawn]) / 10 * 8 / 10, set.Missing.Sum(pawn => Crowns[pawn]) / 10)).ToList();
        return new ShopResponse(Wallet, new PlayerLevel(1, 0, 200), offers,
            OwnedCommanders.Contains(Commanders.Herald) ? [] : [new CommanderOffer(Commanders.Herald, new Price(1000, 100))],
            sets, [.. Today.Where(pawn => !OwnedPawns.Contains(pawn))], Gift, DayEndsInMs);
    }

    private Task<Result<T>> Reply<T>(T value) where T : class => Task.FromResult(Failure is { } code ? Result<T>.Fail(code) : Result<T>.Ok(value));

    private static PawnDefinition Pawn(PawnTypeId id, AbilityId ability, AbilityKind kind, int? uses = null, int? cooldown = null) =>
        new(id, $"pawn.{id}.name", new AbilityDefinition(ability, $"ability.{ability}.name", $"ability.{ability}.description", kind, uses,
            cooldown is { } turns ? new Dictionary<int, int> { [2] = turns, [3] = turns, [4] = turns } : null));
}
