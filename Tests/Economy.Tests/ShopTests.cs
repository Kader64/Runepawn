using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Economy.Tests;

public sealed class ShopTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private readonly PlayerId _player = PlayerId.New();
    private TestModule _module = null!;

    public async Task InitializeAsync() => _module = await TestModule.StartAsync(database.ConnectionString);
    public async Task DisposeAsync() => await _module.DisposeAsync();

    [Fact]
    public async Task New_player_sees_everything_they_can_buy()
    {
        var shop = await _module.ShopAsync(_player);

        Assert.Equal((new Wallet(0, 0), new PlayerLevel(1, 0, 200)), (shop.Wallet, shop.Level));
        // The Wolf is owned and the Trapper is not sold.
        Assert.Equal([PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Siren], shop.Pawns.Select(offer => offer.Pawn));
        Assert.Equal([new CommanderOffer(Commanders.Herald, new Price(1000, 100))], shop.Commanders);
        var set = Assert.Single(shop.Sets);
        Assert.Equal((TestModule.First, 160, 200), (set.Set, set.Runes, set.RegularRunes));
        Assert.Equal([PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Poisoner], set.Pawns);
        Assert.Equal(30, shop.GiftCrowns);
        Assert.Equal(3_600_000, shop.DayEndsInMs);

        Assert.Equal(2, shop.Today.Distinct().Count());
        Assert.All(shop.Pawns, offer =>
        {
            var regular = offer.Pawn == PawnTypes.Jester || offer.Pawn == PawnTypes.Wizard ? 500 : 1000;
            Assert.Equal(regular / 10, offer.Price.Runes);
            Assert.Equal(
                shop.Today.Contains(offer.Pawn) ? (regular * 8 / 10, regular) : (regular, (int?)null), (offer.Price.Crowns, offer.RegularCrowns));
        });
    }

    [Fact]
    public async Task Bought_pawn_is_paid_for_and_owned()
    {
        await GiveAsync(crowns: 1100);
        var price = (await _module.ShopAsync(_player)).Pawns.Single(offer => offer.Pawn == PawnTypes.Siren).Price.Crowns;

        var shop = (await BuyAsync(PawnTypes.Siren, Currency.Crowns, price)).Value!;

        Assert.Equal(new Wallet(1100 - price, 0), shop.Wallet);
        Assert.DoesNotContain(PawnTypes.Siren, shop.Pawns.Select(offer => offer.Pawn));
        Assert.True(await OwnsAsync(PawnTypes.Siren));
        Assert.Equal(ErrorCode.AlreadyOwned, (await BuyAsync(PawnTypes.Siren, Currency.Crowns, price)).Error?.Code);
        Assert.Equal(shop.Wallet, (await _module.ShopAsync(_player)).Wallet);
    }

    [Fact]
    public async Task Commander_can_be_bought_for_runes()
    {
        await GiveAsync(runes: 100);

        var shop = await _module.CallAsync(e => e.BuyCommanderAsync(_player, new BuyCommanderRequest(Commanders.Herald, Currency.Runes, 100)));

        Assert.Equal(new Wallet(0, 0), shop.Value!.Wallet);
        Assert.Empty(shop.Value.Commanders);
    }

    [Fact]
    public async Task Whole_set_is_cheaper_and_rewarded_once()
    {
        await GiveAsync(runes: 170);

        var shop = (await _module.CallAsync(e => e.BuySetAsync(_player, new BuySetRequest(TestModule.First, 160)))).Value!;

        // 50 for the complete set.
        Assert.Equal(new Wallet(0, 60), shop.Wallet);
        Assert.Empty(shop.Sets);
        Assert.Equal([PawnTypes.Siren], shop.Pawns.Select(offer => offer.Pawn));
        Assert.Equal(60, (await _module.ShopAsync(_player)).Wallet.Runes);
    }

    [Theory]
    [InlineData("siren", 100, ErrorCode.NotEnoughCurrency)]
    [InlineData("siren", 90, ErrorCode.PriceChanged)]
    [InlineData("siren", -100, ErrorCode.PriceChanged)]
    [InlineData("trapper", 100, ErrorCode.NotForSale)]
    [InlineData("dragon", 100, ErrorCode.NotForSale)]
    [InlineData("wolf", 100, ErrorCode.AlreadyOwned)]
    public async Task Refused_purchase_takes_nothing(string pawn, int amount, ErrorCode expected)
    {
        await GiveAsync(runes: 99);

        Assert.Equal(expected, (await BuyAsync(new PawnTypeId(pawn), Currency.Runes, amount)).Error?.Code);

        Assert.Equal(99, (await _module.ShopAsync(_player)).Wallet.Runes);
        Assert.False(await OwnsAsync(PawnTypes.Siren));
    }

    [Theory]
    [InlineData("second")]
    [InlineData("unknown")]
    public async Task Set_with_a_pawn_that_is_not_sold_cannot_be_bought(string set)
    {
        await GiveAsync(runes: 1000);

        var result = await _module.CallAsync(e => e.BuySetAsync(_player, new BuySetRequest(new PawnSetId(set), 80)));

        Assert.Equal(ErrorCode.NotForSale, result.Error?.Code);
    }

    [Fact]
    public async Task Requests_sent_together_pay_once()
    {
        await GiveAsync(runes: 1000);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => BuyAsync(PawnTypes.Siren, Currency.Runes, 100)));

        Assert.Single(results, result => result.IsSuccess);
        Assert.All(results.Where(result => !result.IsSuccess), result => Assert.Equal(ErrorCode.AlreadyOwned, result.Error!.Code));
        Assert.Equal(900, (await _module.ShopAsync(_player)).Wallet.Runes);
    }

    [Fact]
    public async Task Paid_item_arrives_later_when_the_delivery_failed()
    {
        await GiveAsync(runes: 100);
        _module.Loadouts.IsBroken = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => BuyAsync(PawnTypes.Siren, Currency.Runes, 100));
        Assert.False(await OwnsAsync(PawnTypes.Siren));

        _module.Loadouts.IsBroken = false;
        var wallet = (await _module.CallAsync(e => e.GetWalletAsync(_player))).Value!.Wallet;

        Assert.Equal(0, wallet.Runes);
        Assert.True(await OwnsAsync(PawnTypes.Siren));
    }

    [Fact]
    public async Task Offers_of_the_day_stay_the_same_until_the_next_day()
    {
        await GiveAsync(crowns: 5000);
        var today = (await _module.ShopAsync(_player)).Today;
        Assert.Equal(today, (await _module.ShopAsync(_player)).Today);

        var offer = (await _module.ShopAsync(_player)).Pawns.Single(offer => offer.Pawn == today[0]);
        await BuyAsync(offer.Pawn, Currency.Crowns, offer.Price.Crowns);
        Assert.Equal([today[1]], (await _module.ShopAsync(_player)).Today);

        _module.Clock.Now += TimeSpan.FromHours(1);
        Assert.Equal(2, (await _module.ShopAsync(_player)).Today.Count);
    }

    [Fact]
    public async Task Gift_can_be_taken_once_a_day()
    {
        Assert.Equal((30, null), Gift(await TakeAsync()));
        Assert.Equal(ErrorCode.GiftAlreadyTaken, (await TakeAsync()).Error?.Code);

        _module.Clock.Now += TimeSpan.FromHours(1);
        Assert.Equal(30, (await _module.ShopAsync(_player)).GiftCrowns);
        Assert.Equal((60, null), Gift(await TakeAsync()));

        Task<Result<ShopResponse>> TakeAsync() => _module.CallAsync(e => e.TakeGiftAsync(_player));
        static (int, int?) Gift(Result<ShopResponse> shop) => (shop.Value!.Wallet.Crowns, shop.Value.GiftCrowns);
    }

    [Fact]
    public async Task Wallet_survives_a_restart_and_is_not_shared()
    {
        await _module.CallAsync(e => e.TakeGiftAsync(_player));

        await _module.DisposeAsync();
        _module = await TestModule.StartAsync(database.ConnectionString);

        Assert.Equal(30, (await _module.CallAsync(e => e.GetWalletAsync(_player))).Value!.Wallet.Crowns);
        Assert.Equal(0, (await _module.CallAsync(e => e.GetWalletAsync(PlayerId.New()))).Value!.Wallet.Crowns);
    }

    private Task<Result<ShopResponse>> BuyAsync(PawnTypeId pawn, Currency currency, int amount) =>
        _module.CallAsync(e => e.BuyPawnAsync(_player, new BuyPawnRequest(pawn, currency, amount)));

    private async Task<bool> OwnsAsync(PawnTypeId pawn) =>
        (await _module.Loadouts.GetCollectionAsync(_player, CancellationToken.None)).Value!.Pawns.Contains(pawn);

    private Task GiveAsync(int crowns = 0, int runes = 0) =>
        database.ExecuteAsync($"INSERT INTO economy.accounts (player_id, crowns, runes) VALUES ('{_player}', {crowns}, {runes})");
}
