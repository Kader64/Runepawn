using Runepawn.Client.ShopView;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Xunit;

namespace Runepawn.Client.Tests.ShopView;

public sealed class ShopStateTests
{
    private readonly FakeShop _server = new();
    private readonly ManualClock _clock = new();
    private readonly ShopState _shop;

    public ShopStateTests() => _shop = new ShopState(_server, _server, _clock);

    [Fact]
    public async Task Sets_have_four_places_with_owned_offered_and_coming_pawns()
    {
        await _shop.LoadAsync();

        Assert.All(_shop.Sets, shelf => Assert.Equal(PawnSetDefinition.Size, shelf.Places.Count));
        var barbarians = Shelf("barbarians");
        Assert.Equal(1, barbarians.Owned);
        Assert.Equal([true, false, false, false], barbarians.Places.Select(place => place.IsOwned));
        Assert.Equal([null, 500, 1000, null], barbarians.Places.Select(place => place.Offer?.Price.Crowns));
        Assert.Equal("pawn.shaman.name", barbarians.Places[3].NameKey);
        // Pawns that were not announced yet have no name.
        Assert.Null(Shelf("doom").Places[3].NameKey);
    }

    [Fact]
    public async Task Failed_load_reports_the_error_and_can_be_repeated()
    {
        _server.Failure = ErrorCode.NoConnection;
        await _shop.LoadAsync();
        Assert.False(_shop.IsLoaded);
        Assert.Equal(ErrorCode.NoConnection, _shop.LoadError?.Code);

        _server.Failure = null;
        await _shop.LoadAsync();
        Assert.True(_shop.IsLoaded);
        Assert.Null(_shop.LoadError);
    }

    [Fact]
    public async Task Failed_refresh_keeps_the_shop()
    {
        await _shop.LoadAsync();
        _server.Failure = ErrorCode.NoConnection;
        await _shop.RefreshAsync();
        Assert.True(_shop.IsLoaded);
        Assert.Null(_shop.LoadError);
    }

    [Theory]
    [InlineData(Currency.Crowns, 450, 400)]
    [InlineData(Currency.Runes, 1250, 300)]
    public async Task Bought_pawn_is_owned_at_once_and_costs_the_price_of_today(Currency currency, int crowns, int runes)
    {
        await _shop.LoadAsync();
        var (bought, error) = await _shop.BuyAsync(_shop.Today[0].Offer!, currency);

        Assert.Null(error);
        Assert.Equal([PawnTypes.Alchemist], bought!.Pawns.Select(pawn => pawn.Id));
        Assert.Equal(0, bought.CompletedSetRunes);
        Assert.Equal(new Wallet(crowns, runes), _shop.Wallet);
        Assert.Equal(2, Shelf("mages").Owned);
        Assert.DoesNotContain(_shop.Today, place => place.Pawn!.Id == PawnTypes.Alchemist);
    }

    [Fact]
    public async Task Completed_set_tells_how_many_runes_it_gave()
    {
        await _shop.LoadAsync();
        var (bought, _) = await _shop.BuyAsync(Shelf("mythical").Offer!);

        Assert.Equal(3, bought!.Pawns.Count);
        Assert.Equal(50, bought.CompletedSetRunes);
        Assert.Equal(400 - 320 + 50, _shop.Wallet.Runes);
        Assert.Null(Shelf("mythical").Offer);
    }

    [Fact]
    public async Task Refused_purchase_gives_nothing_and_reads_the_shop_again()
    {
        await _shop.LoadAsync();
        var offer = _shop.Today[0].Offer!;
        _server.Today.Clear();
        var (bought, error) = await _shop.BuyAsync(offer, Currency.Crowns);

        Assert.Null(bought);
        Assert.Equal(ErrorCode.PriceChanged, error?.Code);
        Assert.Empty(_shop.Today);
        Assert.Equal(1000, Shelf("mages").Places[1].Offer!.Price.Crowns);
        Assert.False(_shop.IsBusy);
    }

    [Fact]
    public async Task Second_purchase_waits_for_the_first_one()
    {
        await _shop.LoadAsync();
        var answer = new TaskCompletionSource();
        _server.Gate = answer.Task;
        var first = _shop.BuyAsync(_shop.Today[0].Offer!, Currency.Crowns);
        var second = await _shop.BuyAsync(_shop.Today[1].Offer!, Currency.Runes);
        Assert.Equal((null, null), second);

        answer.SetResult();
        Assert.NotNull((await first).Bought);
        Assert.Equal(1, _server.Purchases);
    }

    [Fact]
    public async Task Gift_is_taken_once()
    {
        await _shop.LoadAsync();
        Assert.Null(await _shop.TakeGiftAsync());
        Assert.Equal((1280, null), (_shop.Wallet.Crowns, _shop.GiftCrowns));
        await _shop.TakeGiftAsync();
        Assert.Equal(1280, _shop.Wallet.Crowns);
    }

    [Fact]
    public async Task Time_to_new_offers_runs_down_to_zero()
    {
        await _shop.LoadAsync();
        _clock.Now += TimeSpan.FromHours(7);
        Assert.Equal(TimeSpan.FromMinutes(30), _shop.TimeLeft);
        _clock.Now += TimeSpan.FromHours(1);
        Assert.Equal(TimeSpan.Zero, _shop.TimeLeft);
    }

    private SetShelf Shelf(string id) => _shop.Sets.First(shelf => shelf.Set.Id == new PawnSetId(id));

    private sealed class ManualClock : TimeProvider
    {
        public TimeSpan Now { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Now.Ticks;
    }
}
