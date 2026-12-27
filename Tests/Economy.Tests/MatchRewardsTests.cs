using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Economy.Tests;

public sealed class MatchRewardsTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private readonly PlayerId _a = PlayerId.New();
    private readonly PlayerId _b = PlayerId.New();
    private readonly PlayerId _c = PlayerId.New();
    private readonly PlayerId _d = PlayerId.New();
    private TestModule _module = null!;

    public async Task InitializeAsync() => _module = await TestModule.StartAsync(database.ConnectionString);
    public async Task DisposeAsync() => await _module.DisposeAsync();

    [Fact]
    public async Task Both_players_are_paid_and_told()
    {
        var match = TestModule.Match(_a, _b);

        await _module.CompleteAsync(match);

        var (winner, loser) = (SentTo(_a), SentTo(_b));
        Assert.Equal([new Reward(RewardReason.Match, 80, 0), new Reward(RewardReason.FirstWin, 100, 0)], winner.Rewards);
        Assert.Equal((match.Match, 100, new Wallet(180, 0), new PlayerLevel(1, 100, 200)), (winner.Match, winner.Points, winner.Wallet, winner.Level));
        Assert.Equal([new Reward(RewardReason.Match, 40, 0)], loser.Rewards);
        Assert.Equal((60, new Wallet(40, 0)), (loser.Points, loser.Wallet));
        Assert.Equal(winner.Wallet, (await _module.ShopAsync(_a)).Wallet);
    }

    [Fact]
    public async Task Every_place_of_four_has_its_reward()
    {
        await _module.CompleteAsync(TestModule.Match(_a, _b, _c, _d));

        PlayerId[] players = [_a, _b, _c, _d];
        Assert.Equal([200, 130, 90, 60], players.Select(player => SentTo(player).Rewards[0].Crowns));
        Assert.Equal([250, 190, 150, 120], players.Select(player => SentTo(player).Points));
        Assert.Equal([250, 190, 150, 120], _module.Published.Cast<MatchPaid>().Select(paid => paid.Points));
    }

    [Fact]
    public async Task Match_with_a_friend_pays_as_one_against_bots_and_shares_its_limit()
    {
        await _module.CompleteAsync(TestModule.Match(_a, _b, null) with { Mode = GameMode.Friends });
        Assert.Equal([new Reward(RewardReason.Match, 20, 0)], SentTo(_a).Rewards);
        Assert.Equal([new Reward(RewardReason.Match, 10, 0)], SentTo(_b).Rewards);

        await _module.CompleteAsync(TestModule.Match(_a, null));
        await _module.CompleteAsync(TestModule.Match(_a, _b) with { Mode = GameMode.Friends });
        Assert.Empty(SentTo(_a).Rewards);
        Assert.NotEmpty(SentTo(_b).Rewards);
    }

    [Fact]
    public async Task Same_match_is_paid_once()
    {
        var match = TestModule.Match(_a, _b);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _module.CompleteAsync(match)));

        Assert.Equal(180, (await _module.ShopAsync(_a)).Wallet.Crowns);
        Assert.Equal(2, _module.Sent.Count);
    }

    [Fact]
    public async Task First_win_counts_once_a_day()
    {
        await _module.CompleteAsync(TestModule.Match(_a, _b));
        await _module.CompleteAsync(TestModule.Match(_a, _b));
        Assert.DoesNotContain(RewardReason.FirstWin, SentTo(_a).Rewards.Select(reward => reward.Reason));

        _module.Clock.Now += TimeSpan.FromHours(1);
        await _module.CompleteAsync(TestModule.Match(_a, _b));
        Assert.Contains(RewardReason.FirstWin, SentTo(_a).Rewards.Select(reward => reward.Reason));
    }

    [Fact]
    public async Task Player_who_forfeited_gets_nothing()
    {
        await _module.CompleteAsync(TestModule.Match(_a, _b) with { Reason = MatchEndReason.PlayersLeft, Forfeited = [_b] });

        Assert.Equal(_a, Assert.Single(_module.Sent).Player);
        Assert.Equal(0, (await _module.ShopAsync(_b)).Wallet.Crowns);
    }

    [Fact]
    public async Task Aborted_match_gives_nothing()
    {
        await _module.CompleteAsync(TestModule.Match(_a, _b) with { Reason = MatchEndReason.Aborted, Winner = null, Places = [] });

        Assert.Empty(_module.Sent);
    }

    [Fact]
    public async Task Matches_against_bots_pay_less_and_only_a_few_times_a_day()
    {
        await _module.CompleteAsync(TestModule.Match(_a, null));
        Assert.Equal([new Reward(RewardReason.Match, 20, 0)], SentTo(_a).Rewards);
        await _module.CompleteAsync(TestModule.Match(null, null, _a));
        Assert.Equal([new Reward(RewardReason.Match, 10, 0)], SentTo(_a).Rewards);

        await _module.CompleteAsync(TestModule.Match(_a, null));
        Assert.Empty(SentTo(_a).Rewards);
        Assert.Equal((0, new Wallet(30, 0)), (SentTo(_a).Points, SentTo(_a).Wallet));

        _module.Clock.Now += TimeSpan.FromHours(1);
        await _module.CompleteAsync(TestModule.Match(_a, null));
        Assert.Equal(50, SentTo(_a).Wallet.Crowns);
    }

    private MatchRewarded SentTo(PlayerId player) => _module.Sent.Last(sent => sent.Player == player).Message;
}
