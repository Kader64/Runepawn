using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>
/// The room for a match with friends that the player is in. It outlives the menu screen, because the room stays open during the match.
/// The server sends the whole room after every change, so nothing is worked out here.
/// </summary>
internal sealed class FriendsRoom : IDisposable
{
    private readonly IRoomClient _client;
    private readonly IDisposable[] _subscriptions;
    private bool _isBusy;

    public FriendsRoom(IRoomClient client, IClientEventBus events)
    {
        _client = client;
        _subscriptions =
        [
            events.Subscribe<RoomChanged>(OnRoom),
            // The session has ended. During a reconnection the room stays, and the server sends it again after it.
            events.Subscribe<ConnectionStateChanged>(e =>
            {
                if (e.State == ConnectionState.Disconnected) Set(null, null, null);
            }),
        ];
    }

    public event Action? Changed;

    /// <summary><c>null</c> when the player is in no room.</summary>
    public Room? Room { get; private set; }

    /// <summary>Key of a text that says why the player is no longer in the room, unless they left it themselves.</summary>
    public string? Notice { get; private set; }

    /// <summary>Why the last thing the player did in the room was refused. The next change of the room removes it.</summary>
    public Error? Error { get; private set; }

    /// <returns>Why it was refused, or <c>null</c>. The room itself comes as a message.</returns>
    public Task<Error?> CreateAsync() => EnterAsync(_client.CreateRoomAsync());

    /// <inheritdoc cref="CreateAsync"/>
    public Task<Error?> JoinAsync(string code) => EnterAsync(_client.JoinRoomAsync(code));

    public Task LeaveAsync() => RunAsync(() => _client.LeaveRoomAsync());
    public Task SetReadyAsync(bool ready) => RunAsync(() => _client.SetReadyAsync(ready));
    public Task SetBotsAsync(int bots) => RunAsync(() => _client.SetBotsAsync(bots));
    public Task RemoveAsync(PlayerId player) => RunAsync(() => _client.RemovePlayerAsync(player));
    public Task StartAsync() => RunAsync(() => _client.StartRoomAsync());

    public void ClearNotice()
    {
        if (Notice is not null) Set(Room, null, Error);
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions) subscription.Dispose();
    }

    private async Task<Error?> EnterAsync(Task<Result> call)
    {
        ClearNotice();
        return (await call).Error;
    }

    /// <summary>One thing at a time: a second touch before the answer would be about a room that is changing.</summary>
    private async Task RunAsync(Func<Task<Result>> call)
    {
        if (_isBusy) return;
        _isBusy = true;
        try
        {
            var result = await call();
            if (result.Error is { } error && Room is not null) Set(Room, null, error);
        }
        finally
        {
            _isBusy = false;
        }
    }

    private void OnRoom(RoomChanged message)
    {
        var notice = (message.Room, message.Exit) switch
        {
            (null, RoomExit.Removed) => "menu.room.removed",
            (null, null) when Room is not null => "menu.room.closed",
            (null, null) => Notice,
            _ => null,
        };
        Set(message.Room, notice, null);
    }

    private void Set(Room? room, string? notice, Error? error)
    {
        (Room, Notice, Error) = (room, notice, error);
        Changed?.Invoke();
    }
}
