using Runepawn.Client.Menu;
using Runepawn.Client.Tests.Menu;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;
using Xunit;

namespace Runepawn.Client.Tests.MenuLogic;

public sealed class FriendsRoomTests : IDisposable
{
    private readonly FakeBus _events = new();
    private readonly FakeServer _server;
    private readonly FriendsRoom _room;

    public FriendsRoomTests()
    {
        _server = new FakeServer(_events);
        _room = new FriendsRoom(_server, _events);
    }

    public void Dispose() => _room.Dispose();

    [Fact]
    public async Task Room_is_what_the_server_sent_last()
    {
        Assert.Null(await _room.CreateAsync());
        Assert.Equal(FakeServer.Player.Player, _room.Room?.Owner);
        await _room.SetBotsAsync(2);
        Assert.Equal(2, _room.Room?.Bots);
        await _room.LeaveAsync();
        Assert.Equal((null, null), (_room.Room, _room.Notice));
        Assert.Equal(["create", "bots 2", "leave"], _server.RoomCalls);
    }

    [Theory]
    [InlineData(RoomExit.Removed, "menu.room.removed")]
    [InlineData(null, "menu.room.closed")]
    public async Task Player_learns_why_the_room_is_gone(RoomExit? exit, string notice)
    {
        await _room.CreateAsync();
        _server.SendRoom(null, exit);
        Assert.Equal((null, notice), (_room.Room, _room.Notice));

        // The next connection brings the same answer, which is no news.
        _server.SendRoom(null);
        Assert.Equal(notice, _room.Notice);

        _server.RoomError = ErrorCode.RoomNotFound;
        Assert.Equal(ErrorCode.RoomNotFound, (await _room.JoinAsync("ABCDEF"))?.Code);
        Assert.Null(_room.Notice);
    }

    [Fact]
    public void Player_who_was_in_no_room_gets_no_notice()
    {
        _server.SendRoom(null);
        Assert.Null(_room.Notice);
    }

    [Fact]
    public async Task Refusal_stays_until_the_room_changes()
    {
        await _room.CreateAsync();
        _server.RoomError = ErrorCode.RoomNotReady;
        await _room.StartAsync();
        Assert.Equal(ErrorCode.RoomNotReady, _room.Error?.Code);

        _server.SendRoom(FakeServer.OwnRoom());
        Assert.Null(_room.Error);
    }

    [Fact]
    public async Task Room_outlives_a_broken_connection_but_not_the_session()
    {
        await _room.CreateAsync();
        _events.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
        Assert.NotNull(_room.Room);

        _events.Publish(new ConnectionStateChanged(ConnectionState.Disconnected));
        Assert.Equal((null, null), (_room.Room, _room.Notice));
    }

    [Theory]
    [InlineData("k7mwq4", "K7MWQ4")]
    [InlineData(" K7M-WQ4 ", "K7MWQ4")]
    [InlineData("0OI1K7", "K7")]
    [InlineData("K7MWQ4ZZ", "K7MWQ4")]
    public void Written_code_is_cleaned(string text, string code) => Assert.Equal(code, RoomCode.Clean(text));

    [Theory]
    [InlineData("Zagrajmy! Kod: K7MWQ4.", "K7MWQ4")]
    [InlineData("k7mwq4", "K7MWQ4")]
    [InlineData("", "")]
    public void Code_is_found_in_a_pasted_message(string text, string code) => Assert.Equal(code, RoomCode.Find(text));
}
