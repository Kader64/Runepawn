using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Matchmaking.Tests;

public sealed class RoomTests(Database database) : IClassFixture<Database>, IAsyncLifetime
{
    private TestModule _module = null!;
    private readonly PlayerId _anna = PlayerId.New();
    private readonly PlayerId _bartek = PlayerId.New();
    private readonly PlayerId _celina = PlayerId.New();

    public async Task InitializeAsync() => _module = await TestModule.StartAsync(database.ConnectionString);

    public async Task DisposeAsync() => await _module.DisposeAsync();

    [Fact]
    public async Task Friends_join_with_the_code_and_everyone_sees_the_room()
    {
        var code = await OpenAsync(_anna);
        Assert.Equal(JoinRoomRequest.CodeLength, code.Length);
        Assert.All(code, character => Assert.Contains(character, JoinRoomRequest.CodeCharacters));

        Assert.Null(await JoinAsync(_bartek, $" {code.ToLowerInvariant()}"));

        Assert.Equal(RoomOf(_anna).Code, RoomOf(_bartek).Code);
        Assert.Equal(_anna, RoomOf(_bartek).Owner);
        Assert.Equal([(_anna, RoomMemberState.Ready), (_bartek, RoomMemberState.NotReady)], States(_bartek));
        Assert.Equal(States(_bartek), States(_anna));
        Assert.False(RoomOf(_anna).CanStart);
    }

    [Fact]
    public async Task Owner_starts_when_everyone_is_ready_and_the_room_stays_for_the_next_match()
    {
        await FillAsync();
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));
        await ReadyAsync(_bartek);
        Assert.Null(await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(2))));
        // A new bot takes back what the others agreed to.
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));
        await ReadyAsync(_bartek);
        Assert.True(RoomOf(_anna).CanStart);
        Assert.Equal(ErrorCode.NotRoomOwner, await StartAsync(_bartek));

        Assert.Null(await StartAsync(_anna));

        var match = Assert.Single(_module.Matches);
        Assert.Equal([_anna, _bartek], match.Players);
        Assert.Equal((GameMode.Friends, 2), (match.Mode, match.Bots));
        Assert.Equal([(_anna, RoomMemberState.Playing), (_bartek, RoomMemberState.Playing)], States(_anna));
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));

        await _module.PublishAsync(new MatchCompleted(match.Match, match.Players, _anna, MatchEndReason.AllPawnsHome, DateTimeOffset.UtcNow,
            [_anna, _bartek, null, null], [], match.Mode, DateTimeOffset.UtcNow, 1, []));
        Assert.Equal([(_anna, RoomMemberState.Ready), (_bartek, RoomMemberState.NotReady)], States(_bartek));
        Assert.Equal(2, RoomOf(_anna).Bots);
        await ReadyAsync(_bartek);
        Assert.Null(await StartAsync(_anna));
        Assert.Equal(2, _module.Matches.Count);
    }

    [Fact]
    public async Task Leaving_a_match_with_friends_returns_to_the_room_without_a_penalty()
    {
        await FillAsync();
        await ReadyAsync(_bartek);
        await StartAsync(_anna);
        var match = _module.Matches.Single();

        await _module.PublishAsync(new PlayerLeftMatch(match.Match, _bartek, false, true, _module.Clock.GetUtcNow(), match.Mode));

        Assert.Equal(0, (await _module.GetPenaltyAsync(_bartek)).BlockedForMs);
        Assert.Equal([(_anna, RoomMemberState.Playing), (_bartek, RoomMemberState.NotReady)], States(_bartek));
        await ReadyAsync(_bartek);
        Assert.False(RoomOf(_bartek).CanStart);
    }

    [Fact]
    public async Task Player_in_a_room_cannot_search_and_one_who_searches_cannot_enter_a_room()
    {
        var code = await OpenAsync(_anna);
        Assert.Equal(ErrorCode.AlreadyInRoom, await _module.JoinAsync(_anna));
        Assert.Equal(ErrorCode.AlreadyInRoom, await _module.RoomAsync(rooms => rooms.CreateRoomAsync(_anna)));
        await OpenAsync(_celina);
        Assert.Equal(ErrorCode.AlreadyInRoom, await JoinAsync(_celina, code));
        // The same room again, because the first reply was lost.
        Assert.Null(await JoinAsync(_anna, code));

        await _module.JoinAsync(_bartek);
        Assert.Equal(ErrorCode.AlreadyInQueue, await JoinAsync(_bartek, code));

        await _module.RoomAsync(rooms => rooms.LeaveRoomAsync(_anna));
        Assert.Equal(new RoomChanged(null, RoomExit.Left), _module.SentTo(_anna).Last());
        Assert.Equal(ErrorCode.NotInRoom, await _module.RoomAsync(rooms => rooms.LeaveRoomAsync(_anna)));
        // An empty room is gone.
        Assert.Equal(ErrorCode.RoomNotFound, await JoinAsync(_anna, code));
        Assert.Null(await _module.JoinAsync(_anna));
    }

    [Fact]
    public async Task Room_has_four_places_for_players_and_bots()
    {
        var code = await FillAsync();
        Assert.Equal(ErrorCode.InvalidRequest, await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(3))));
        Assert.Equal(ErrorCode.InvalidRequest, await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(-1))));
        Assert.Equal(ErrorCode.NotRoomOwner, await _module.RoomAsync(rooms => rooms.SetBotsAsync(_bartek, new(1))));
        Assert.Null(await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(2))));
        Assert.Equal(ErrorCode.RoomFull, await JoinAsync(_celina, code));
        Assert.Null(await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(1))));
        await ReadyAsync(_bartek);

        Assert.Null(await JoinAsync(_celina, code));

        Assert.Equal([(_anna, RoomMemberState.Ready), (_bartek, RoomMemberState.NotReady), (_celina, RoomMemberState.NotReady)], States(_celina));
    }

    [Fact]
    public async Task Owner_alone_needs_at_least_one_bot_to_start()
    {
        await OpenAsync(_anna);
        Assert.False(RoomOf(_anna).CanStart);
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));

        await _module.RoomAsync(rooms => rooms.SetBotsAsync(_anna, new(1)));
        Assert.True(RoomOf(_anna).CanStart);
        Assert.Null(await StartAsync(_anna));

        var match = Assert.Single(_module.Matches);
        Assert.Equal([_anna], match.Players);
        Assert.Equal((GameMode.Friends, 1), (match.Mode, match.Bots));
    }

    [Fact]
    public async Task Owner_removes_a_player_and_the_next_one_takes_over_after_the_owner()
    {
        var code = await FillAsync();
        await JoinAsync(_celina, code);
        Assert.Equal(ErrorCode.NotRoomOwner, await RemoveAsync(_bartek, _celina));
        Assert.Equal(ErrorCode.InvalidRequest, await RemoveAsync(_anna, _anna));

        Assert.Null(await RemoveAsync(_anna, _bartek));
        Assert.Equal(new RoomChanged(null, RoomExit.Removed), _module.SentTo(_bartek).Last());
        Assert.Null(await RemoveAsync(_anna, _bartek));

        await _module.RoomAsync(rooms => rooms.LeaveRoomAsync(_anna));
        Assert.Equal(_celina, RoomOf(_celina).Owner);
    }

    [Fact]
    public async Task Ready_needs_a_complete_loadout_also_at_the_start()
    {
        await FillAsync();
        var complete = _module.OnLoadoutCheck;
        _module.OnLoadoutCheck = player => player == _bartek ? Task.FromResult(Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete)) : complete(player);
        Assert.Equal(ErrorCode.LoadoutIncomplete, await ReadyAsync(_bartek));

        _module.OnLoadoutCheck = complete;
        Assert.Null(await ReadyAsync(_bartek));
        _module.OnLoadoutCheck = player => player == _bartek ? Task.FromResult(Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete)) : complete(player);
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));
        Assert.Equal((_bartek, RoomMemberState.NotReady), States(_anna)[1]);

        _module.OnLoadoutCheck = complete;
        await ReadyAsync(_bartek);
        _module.OnLoadoutCheck = _ => Task.FromResult(Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete));
        Assert.Equal(ErrorCode.LoadoutIncomplete, await StartAsync(_anna));
        Assert.Empty(_module.Matches);
    }

    [Fact]
    public async Task Player_who_lost_the_connection_has_five_minutes_to_return()
    {
        await FillAsync();
        await ReadyAsync(_bartek);
        await _module.PublishAsync(new PlayerDisconnected(_bartek));
        Assert.Equal((_bartek, RoomMemberState.Away), States(_anna)[1]);
        Assert.Equal(ErrorCode.RoomNotReady, await StartAsync(_anna));

        _module.Clock.Advance(TimeSpan.FromMinutes(4));
        await _module.PublishAsync(new PlayerConnected(_bartek));
        Assert.Equal((_bartek, RoomMemberState.NotReady), States(_bartek)[1]);
        _module.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal(2, RoomOf(_anna).Members.Count);

        // The owner keeps the room for the same time, e.g. while sending the code in another app.
        await _module.PublishAsync(new PlayerDisconnected(_anna));
        Assert.Equal(_anna, RoomOf(_bartek).Owner);
        _module.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(_bartek, RoomOf(_bartek).Owner);
        await _module.PublishAsync(new PlayerConnected(_anna));
        Assert.Equal(new RoomChanged(null), _module.SentTo(_anna).Last());
    }

    [Fact]
    public async Task Time_to_return_to_the_room_starts_after_the_match()
    {
        await FillAsync();
        await ReadyAsync(_bartek);
        await StartAsync(_anna);
        var match = _module.Matches.Single();
        await _module.PublishAsync(new PlayerDisconnected(_bartek));
        _module.Clock.Advance(TimeSpan.FromMinutes(20));
        Assert.Equal((_bartek, RoomMemberState.Playing), States(_anna)[1]);

        await _module.PublishAsync(new MatchCreationFailed(match.Match, match.Players, new Error(ErrorCode.MatchCreationFailed)));

        Assert.Equal((_bartek, RoomMemberState.Away), States(_anna)[1]);
        _module.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Single(RoomOf(_anna).Members);
    }

    [Theory]
    [InlineData("""{"startNowAfterSeconds":10,"botsJoinAfterSeconds":10,"roomPlaceKeptMinutes":5}""")]
    [InlineData("""{"startNowAfterSeconds":10,"botsJoinAfterSeconds":30}""")]
    public void Wrong_times_are_refused(string json) => Assert.Throws<InvalidDataException>(() => MatchmakingTimes.Parse(json));

    /// <summary>Anna's room with Bartek in it.</summary>
    private async Task<string> FillAsync()
    {
        var code = await OpenAsync(_anna);
        Assert.Null(await JoinAsync(_bartek, code));
        return code;
    }

    private async Task<string> OpenAsync(PlayerId owner)
    {
        Assert.Null(await _module.RoomAsync(rooms => rooms.CreateRoomAsync(owner)));
        return RoomOf(owner).Code;
    }

    private Task<ErrorCode?> JoinAsync(PlayerId player, string code) => _module.RoomAsync(rooms => rooms.JoinRoomAsync(player, new(code)));
    private Task<ErrorCode?> ReadyAsync(PlayerId player) => _module.RoomAsync(rooms => rooms.SetReadyAsync(player, new(true)));
    private Task<ErrorCode?> StartAsync(PlayerId owner) => _module.RoomAsync(rooms => rooms.StartRoomAsync(owner));
    private Task<ErrorCode?> RemoveAsync(PlayerId owner, PlayerId player) => _module.RoomAsync(rooms => rooms.RemovePlayerAsync(owner, new(player)));

    private Room RoomOf(PlayerId player) => _module.SentTo(player).OfType<RoomChanged>().Last().Room!;
    private (PlayerId, RoomMemberState)[] States(PlayerId viewer) => [.. RoomOf(viewer).Members.Select(member => (member.Player.Player, member.State))];
}
