using Runepawn.Client.LoadoutView;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Xunit;

namespace Runepawn.Client.Tests.LoadoutView;

public sealed class LoadoutEditorTests
{
    private readonly FakeLoadoutClient _client = new();
    private readonly FakeEconomyClient _economy = new();
    private readonly LoadoutEditor _editor;

    public LoadoutEditorTests() => _editor = new LoadoutEditor(_client, _economy);

    [Fact]
    public async Task Loads_the_saved_loadout_without_saving_it_again()
    {
        await _editor.LoadAsync();

        Assert.True(_editor.IsLoaded);
        Assert.Equal(FakeLoadoutClient.Default.Pawns, _editor.Slots.Select(slot => slot!.Value));
        Assert.Equal(SaveState.Saved, _editor.SaveState);
        Assert.Empty(_client.SaveRequests);
    }

    [Fact]
    public async Task Open_loadout_is_the_active_one_and_the_others_keep_their_changes()
    {
        await _editor.LoadAsync();
        var gate = new TaskCompletionSource();
        _client.SaveGate = gate.Task;

        // The second change of the first loadout still waits when the player opens the second one.
        _editor.Place(PawnTypes.Trapper, 0);
        _editor.Place(PawnTypes.Assassin, 1);
        _editor.Open(2);
        Assert.Equal(FakeLoadoutClient.Default.Pawns, _editor.Slots.Select(slot => slot!.Value));
        gate.SetResult();

        Assert.Equal(SaveState.Saved, _editor.SaveState);
        Assert.Equal(2, _client.Number);
        Assert.Equal([PawnTypes.Trapper, PawnTypes.Assassin], _client.All[0].Pawns.Take(2));
        Assert.Equal(FakeLoadoutClient.Default.Pawns, _client.All[1].Pawns);

        // An incomplete loadout is active too, so that it blocks a match, and it keeps its gap here.
        _editor.Remove(PawnTypes.Wolf);
        _editor.Open(3);
        _editor.Open(2);
        Assert.Equal(SaveState.Incomplete, _editor.SaveState);
        Assert.Null(_editor.Slots[0]);
        Assert.Equal(2, _client.Number);
    }

    [Fact]
    public async Task Failed_load_reports_the_error_and_can_be_repeated()
    {
        _client.Failure = ErrorCode.NoConnection;
        await _editor.LoadAsync();
        Assert.False(_editor.IsLoaded);
        Assert.Equal(ErrorCode.NoConnection, _editor.LoadError?.Code);

        _client.Failure = null;
        await _editor.LoadAsync();
        Assert.True(_editor.IsLoaded);
        Assert.Null(_editor.LoadError);
    }

    [Fact]
    public async Task Prices_are_asked_for_only_when_something_is_missing()
    {
        await _editor.LoadAsync();
        Assert.Equal(0, _economy.Requests);

        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        await _editor.LoadAsync();
        Assert.Equal(new Price(500, 50), _editor.PriceOf(PawnTypes.Trapper));
        Assert.Null(_editor.PriceOf(PawnTypes.Wolf));
    }

    [Fact]
    public async Task Broken_shop_leaves_the_loadout_working()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Failure = ErrorCode.NoConnection;

        await _editor.LoadAsync();

        Assert.True(_editor.IsLoaded);
        Assert.Null(_editor.LoadError);
        Assert.Null(_editor.PriceOf(PawnTypes.Trapper));
    }

    [Fact]
    public async Task Refresh_finds_a_bought_pawn_and_keeps_the_edited_loadout()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        await _editor.LoadAsync();
        _editor.Remove(PawnTypes.Wolf);

        _client.OwnedPawns.Add(PawnTypes.Trapper);
        await _editor.RefreshAsync();

        Assert.True(_editor.Owns(PawnTypes.Trapper));
        Assert.Null(_editor.PriceOf(PawnTypes.Trapper));
        Assert.Equal(1, _editor.MissingPawns);
    }

    [Fact]
    public async Task Bought_pawn_can_be_placed_at_once()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        _economy.Wallet = new Wallet(600, 0);
        await _editor.LoadAsync();

        Assert.Null(await _editor.BuyAsync(PawnTypes.Trapper, Currency.Crowns));

        Assert.True(_editor.Owns(PawnTypes.Trapper));
        Assert.Equal(new Wallet(100, 0), _editor.Wallet);
        Assert.True(_editor.Place(PawnTypes.Trapper, 0));
    }

    [Theory]
    [InlineData(Currency.Crowns, 0)]
    [InlineData(Currency.Runes, 50)]
    public async Task Last_pawn_of_a_set_tells_the_runes_for_the_set(Currency currency, int cost)
    {
        _client.Sets.Add(new PawnSetDefinition(new PawnSetId("test"), "name", "#ffffff", [PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Jester, PawnTypes.Trapper], []));
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        _economy.Wallet = new Wallet(600, 60);
        _economy.SetReward = 30;
        await _editor.LoadAsync();

        Assert.Null(await _editor.BuyAsync(PawnTypes.Trapper, currency));

        Assert.Equal(60 - cost + 30, _editor.Wallet!.Runes);
        Assert.Equal(30, _editor.CompletedSetRunes);
    }

    [Fact]
    public async Task Bought_commander_can_be_chosen()
    {
        _client.MoreCommanders.Add(new CommanderDefinition(Commanders.Herald, "name", "description", null));
        _economy.CommanderPrices[Commanders.Herald] = 1000;
        _economy.Wallet = new Wallet(0, 100);
        await _editor.LoadAsync();
        Assert.Equal(new Price(1000, 100), _editor.PriceOf(Commanders.Herald));
        Assert.False(_editor.Choose(Commanders.Herald));

        Assert.Null(await _editor.BuyAsync(Commanders.Herald, Currency.Runes));

        Assert.Null(_editor.PriceOf(Commanders.Herald));
        Assert.True(_editor.Choose(Commanders.Herald));
        Assert.Equal(Commanders.Herald, _client.Stored.Commander);
    }

    [Fact]
    public async Task Refused_purchase_reads_the_prices_again()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        _economy.Wallet = new Wallet(1000, 0);
        await _editor.LoadAsync();
        _economy.Prices[PawnTypes.Trapper] = 600;

        var error = await _editor.BuyAsync(PawnTypes.Trapper, Currency.Crowns);

        Assert.Equal(ErrorCode.PriceChanged, error?.Code);
        Assert.False(_editor.Owns(PawnTypes.Trapper));
        Assert.Equal(600, _editor.PriceOf(PawnTypes.Trapper)?.Crowns);
        Assert.False(_editor.IsBuying);
    }

    [Fact]
    public async Task Only_one_purchase_runs_at_a_time()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        _economy.Wallet = new Wallet(1000, 0);
        await _editor.LoadAsync();
        var gate = new TaskCompletionSource();
        _economy.PurchaseGate = gate.Task;

        var first = _editor.BuyAsync(PawnTypes.Trapper, Currency.Crowns);
        Assert.True(_editor.IsBuying);
        Assert.Null(await _editor.BuyAsync(PawnTypes.Trapper, Currency.Crowns));
        gate.SetResult();
        await first;

        Assert.Equal(1, _economy.Purchases);
        Assert.True(_editor.Owns(PawnTypes.Trapper));
    }

    [Fact]
    public async Task Incomplete_loadout_is_saved_and_announced()
    {
        var announced = new List<PlayerLoadout>();
        _editor.Saved += announced.Add;
        await _editor.LoadAsync();

        _editor.Remove(PawnTypes.Wolf);
        _editor.RemoveCommander();

        Assert.Equal(SaveState.Incomplete, _editor.SaveState);
        Assert.Equal(1, _editor.MissingPawns);
        Assert.Equal(FakeLoadoutClient.Default.Pawns.Skip(1), _client.Stored.Pawns);
        Assert.Null(_client.Stored.Commander);
        Assert.Equal(_client.SaveRequests, announced);

        Assert.True(_editor.Choose(Commanders.Oracle));
        Assert.True(_editor.Add(PawnTypes.Assassin));
        Assert.Equal(PawnTypes.Assassin, _client.Stored.Pawns[0]);
        Assert.Equal(SaveState.Saved, _editor.SaveState);
    }

    [Fact]
    public async Task Pawn_already_in_the_loadout_trades_places()
    {
        await _editor.LoadAsync();

        _editor.Place(PawnTypes.Wolf, 3);

        Assert.Equal([PawnTypes.Poisoner, PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Wolf], _client.Stored.Pawns);
    }

    [Fact]
    public async Task Pawn_cannot_be_added_twice_or_to_a_full_loadout()
    {
        await _editor.LoadAsync();
        Assert.False(_editor.Add(PawnTypes.Trapper));

        _editor.Remove(PawnTypes.Wolf);
        Assert.False(_editor.Add(PawnTypes.Jester));
        Assert.Single(_client.SaveRequests);
    }

    [Fact]
    public async Task Pawn_the_player_does_not_own_cannot_be_placed()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        await _editor.LoadAsync();

        Assert.False(_editor.Place(PawnTypes.Trapper, 0));
        Assert.False(_editor.Choose(new CommanderId("unknown")));
        Assert.Empty(_client.SaveRequests);
    }

    [Fact]
    public async Task Broken_saved_loadout_becomes_an_empty_slot()
    {
        _client.Stored = new PlayerLoadout(
            [PawnTypes.Wolf, PawnTypes.Wolf, new PawnTypeId("from_newer_version"), PawnTypes.Jester], new CommanderId("unknown"));

        await _editor.LoadAsync();

        Assert.Equal(2, _editor.MissingPawns);
        Assert.Null(_editor.Commander);
        Assert.Equal(SaveState.Incomplete, _editor.SaveState);
        Assert.Empty(_client.SaveRequests);
    }

    [Fact]
    public async Task Changes_during_a_save_are_sent_once_with_the_newest_state()
    {
        await _editor.LoadAsync();
        var gate = new TaskCompletionSource();
        _client.SaveGate = gate.Task;

        _editor.Place(PawnTypes.Trapper, 0);
        _editor.Place(PawnTypes.Assassin, 0);
        _editor.Place(PawnTypes.Wolf, 1);
        Assert.Equal(SaveState.Saving, _editor.SaveState);
        Assert.Single(_client.SaveRequests);

        gate.SetResult();
        await WaitUntilAsync(() => _editor.SaveState == SaveState.Saved);

        Assert.Equal(2, _client.SaveRequests.Count);
        Assert.Equal([PawnTypes.Assassin, PawnTypes.Wolf, PawnTypes.Wizard, PawnTypes.Poisoner], _client.Stored.Pawns);
    }

    [Fact]
    public async Task Failed_save_keeps_the_choice_and_can_be_repeated()
    {
        await _editor.LoadAsync();
        _client.Failure = ErrorCode.NoConnection;

        _editor.Place(PawnTypes.Trapper, 0);
        Assert.Equal(SaveState.Failed, _editor.SaveState);
        Assert.Equal(PawnTypes.Trapper, _editor.Slots[0]);
        _editor.Remove(PawnTypes.Trapper);
        Assert.Equal(SaveState.Failed, _editor.SaveState);
        _editor.Add(PawnTypes.Trapper);

        _client.Failure = null;
        _editor.RetrySave();
        Assert.Equal(SaveState.Saved, _editor.SaveState);
        Assert.Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
    }

    [Fact]
    public async Task Pawns_of_the_loadout_come_first()
    {
        await _editor.LoadAsync();
        _editor.Place(PawnTypes.Assassin, 0);

        var pawns = _editor.PawnsWith(AbilityFilter.All.Matches).Select(pawn => pawn.Id).ToList();
        Assert.Equal(_client.Stored.Pawns, pawns.Take(4));
        Assert.Equal(6, pawns.Count);
    }

    [Fact]
    public async Task Filter_returns_pawns_of_one_kind()
    {
        await _editor.LoadAsync();

        Assert.Equal(6, _editor.PawnsWith(AbilityFilter.All.Matches).Count());
        Assert.Equal([PawnTypes.Wolf, PawnTypes.Jester], PawnsOf("loadout.filter.passive"));
        Assert.Equal([PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Trapper, PawnTypes.Assassin], PawnsOf("loadout.filter.charges"));
        Assert.Empty(PawnsOf("loadout.filter.cooldown"));

        IEnumerable<PawnTypeId> PawnsOf(string key) =>
            _editor.PawnsWith(AbilityFilter.Kinds.Single(kind => kind.NameKey == key).Matches).Select(pawn => pawn.Id);
    }

    [Theory]
    [InlineData(AbilityKind.Passive, null, null, "loadout.filter.passive")]
    [InlineData(AbilityKind.Home, null, null, "loadout.filter.in_home")]
    [InlineData(AbilityKind.Active, 1, null, "loadout.filter.charges")]
    [InlineData(AbilityKind.ActiveTurn, null, 3, "loadout.filter.cooldown")]
    [InlineData(AbilityKind.Active, null, null, "loadout.filter.all")]
    public void Every_ability_has_an_icon(AbilityKind kind, int? uses, int? cooldown, string expected)
    {
        var ability = new AbilityDefinition(Abilities.Scent, "name", "description", kind, uses,
            cooldown is { } turns ? new Dictionary<int, int> { [2] = turns, [3] = turns, [4] = turns } : null);

        Assert.Equal(expected, AbilityFilter.Of(ability).NameKey);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }
}
