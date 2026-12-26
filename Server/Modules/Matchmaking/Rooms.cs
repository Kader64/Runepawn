using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

/// <summary>
/// All rooms for matches with friends. They are kept in memory, so a server restart closes them. Whether somebody from a room is
/// playing is known only to <see cref="MatchQueue"/>, which never calls this class, so its lock may be taken under this one.
/// </summary>
internal sealed class Rooms(MatchQueue queue, IPlayerNotifier notifier, TimeProvider clock, MatchmakingTimes times, ILogger<Rooms> logger) : IDisposable
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, OpenRoom> _byCode = [];
    private readonly Dictionary<PlayerId, OpenRoom> _byPlayer = [];

    private sealed class Member(PlayerSummary summary)
    {
        public PlayerSummary Summary => summary;
        public PlayerId Player => summary.Player;
        public bool IsReady { get; set; }
        /// <summary>Takes the place away. Exists only while the player has no connection.</summary>
        public ITimer? Away { get; set; }
    }

    private sealed class OpenRoom(string code)
    {
        public string Code => code;
        /// <summary>In the order in which they joined. The first one is the owner.</summary>
        public List<Member> Members { get; } = [];
        public int Bots { get; set; }
        public Member Owner => Members[0];
        public int FreePlaces => Room.Places - Members.Count - Bots;

        /// <summary>They agreed to play with others than those who are here now.</summary>
        public void ForgetReady()
        {
            foreach (var member in Members) member.IsReady = false;
        }
    }

    public bool Contains(PlayerId player)
    {
        lock (_lock) return _byPlayer.ContainsKey(player);
    }

    /// <summary>The player must be reserved in the queue, so that they cannot start a search at the same time.</summary>
    /// <returns>The reason for refusal or <c>null</c>.</returns>
    public ErrorCode? Create(PlayerSummary player)
    {
        lock (_lock)
        {
            if (_byPlayer.ContainsKey(player.Player)) return ErrorCode.AlreadyInRoom;
            string code;
            do code = RandomNumberGenerator.GetString(JoinRoomRequest.CodeCharacters, JoinRoomRequest.CodeLength);
            while (_byCode.ContainsKey(code));
            var room = new OpenRoom(code);
            _byCode.Add(code, room);
            Add(room, player);
            return null;
        }
    }

    /// <inheritdoc cref="Create"/>
    public ErrorCode? Join(PlayerSummary player, string code)
    {
        lock (_lock)
        {
            var room = _byCode.GetValueOrDefault(code.Trim().ToUpperInvariant());
            if (_byPlayer.TryGetValue(player.Player, out var current))
            {
                if (current != room) return ErrorCode.AlreadyInRoom;
                // The first reply was lost.
                Announce(room);
                return null;
            }
            if (room is null) return ErrorCode.RoomNotFound;
            if (room.FreePlaces == 0) return ErrorCode.RoomFull;
            Add(room, player);
            return null;
        }
    }

    public ErrorCode? Leave(PlayerId player)
    {
        lock (_lock)
        {
            if (!_byPlayer.TryGetValue(player, out var room)) return ErrorCode.NotInRoom;
            Remove(room, player, RoomExit.Left);
            return null;
        }
    }

    public ErrorCode? SetReady(PlayerId player, bool ready)
    {
        lock (_lock)
        {
            if (!_byPlayer.TryGetValue(player, out var room)) return ErrorCode.NotInRoom;
            room.Members.Single(member => member.Player == player).IsReady = ready;
            Announce(room);
            return null;
        }
    }

    public ErrorCode? SetBots(PlayerId owner, int bots)
    {
        lock (_lock)
        {
            if (FindOwned(owner, out var room) is { } error) return error;
            if (bots < 0 || bots > Room.Places - room.Members.Count) return ErrorCode.InvalidRequest;
            if (bots == room.Bots) return null;
            room.Bots = bots;
            room.ForgetReady();
            Announce(room);
            return null;
        }
    }

    public ErrorCode? RemovePlayer(PlayerId owner, PlayerId player)
    {
        lock (_lock)
        {
            if (FindOwned(owner, out var room) is { } error) return error;
            if (player == owner) return ErrorCode.InvalidRequest;
            // They may have just left by themselves.
            if (_byPlayer.GetValueOrDefault(player) == room) Remove(room, player, RoomExit.Removed);
            return null;
        }
    }

    /// <summary>The players of a match that could start now. Their loadouts still have to be checked.</summary>
    public ErrorCode? FindPlayers(PlayerId owner, out IReadOnlyList<PlayerId> players)
    {
        lock (_lock)
        {
            players = [];
            if (FindOwned(owner, out var room) is { } error) return error;
            if (!CanStart(room)) return ErrorCode.RoomNotReady;
            players = [.. room.Members.Select(member => member.Player)];
            return null;
        }
    }

    /// <param name="players">From <see cref="FindPlayers"/>. Nothing starts when the room has changed since then.</param>
    public ErrorCode? Start(PlayerId owner, IReadOnlyList<PlayerId> players, out MatchFound? found)
    {
        lock (_lock)
        {
            found = null;
            if (FindOwned(owner, out var room) is { } error) return error;
            var match = MatchId.New();
            if (!CanStart(room) || !room.Members.Select(member => member.Player).SequenceEqual(players) || !queue.TryStart(match, players))
                return ErrorCode.RoomNotReady;
            room.ForgetReady();
            Announce(room);
            found = new MatchFound(match, players, GameMode.Friends, room.Bots);
            return null;
        }
    }

    /// <summary>The players are out of a match, so they are back in the room.</summary>
    public void Return(IReadOnlyList<PlayerId> players)
    {
        lock (_lock)
        {
            foreach (var room in players.Select(player => _byPlayer.GetValueOrDefault(player)).OfType<OpenRoom>().Distinct())
            {
                foreach (var member in room.Members.Where(member => member.Away is not null && players.Contains(member.Player))) KeepPlace(member);
                Announce(room);
            }
        }
    }

    public void Disconnect(PlayerId player)
    {
        lock (_lock)
        {
            if (!_byPlayer.TryGetValue(player, out var room)) return;
            var member = room.Members.Single(member => member.Player == player);
            member.IsReady = false;
            KeepPlace(member);
            Announce(room);
        }
    }

    /// <summary>Tells the player about their room, also that there is none.</summary>
    public void Connect(PlayerId player)
    {
        lock (_lock)
        {
            if (!_byPlayer.TryGetValue(player, out var room))
            {
                _ = SendAsync(player, new RoomChanged(null));
                return;
            }
            var member = room.Members.Single(member => member.Player == player);
            member.Away?.Dispose();
            member.Away = null;
            Announce(room);
        }
    }

    public void Dispose()
    {
        lock (_lock)
            foreach (var member in _byCode.Values.SelectMany(room => room.Members)) member.Away?.Dispose();
    }

    // Everything below is called under the lock.

    private ErrorCode? FindOwned(PlayerId owner, out OpenRoom room)
    {
        if (!_byPlayer.TryGetValue(owner, out room!)) return ErrorCode.NotInRoom;
        return room.Owner.Player == owner ? null : ErrorCode.NotRoomOwner;
    }

    private void Add(OpenRoom room, PlayerSummary player)
    {
        room.ForgetReady();
        room.Members.Add(new Member(player));
        _byPlayer.Add(player.Player, room);
        Announce(room);
    }

    private void Remove(OpenRoom room, PlayerId player, RoomExit exit)
    {
        var member = room.Members.Single(member => member.Player == player);
        member.Away?.Dispose();
        room.Members.Remove(member);
        _byPlayer.Remove(player);
        _ = SendAsync(player, new RoomChanged(null, exit));
        if (room.Members.Count == 0)
        {
            _byCode.Remove(room.Code);
            return;
        }
        room.ForgetReady();
        Announce(room);
    }

    /// <summary>Starts the time that a player without a connection has to come back.</summary>
    private void KeepPlace(Member member)
    {
        member.Away?.Dispose();
        ITimer? timer = null;
        timer = member.Away = clock.CreateTimer(_ => Expire(), null, times.RoomPlaceKept, Timeout.InfiniteTimeSpan);

        void Expire()
        {
            lock (_lock)
            {
                // The player came back or left in the meantime. One who is still in a match gets the time again after it.
                if (member.Away != timer || queue.IsPlaying(member.Player)) return;
                Remove(_byPlayer[member.Player], member.Player, RoomExit.Left);
            }
        }
    }

    private RoomMemberState StateOf(OpenRoom room, Member member) =>
        queue.IsPlaying(member.Player) ? RoomMemberState.Playing
        : member.Away is not null ? RoomMemberState.Away
        : member.IsReady || member == room.Owner ? RoomMemberState.Ready
        : RoomMemberState.NotReady;

    private bool CanStart(OpenRoom room) =>
        room.Members.Count + room.Bots >= Room.MinPlaces && room.Members.All(member => StateOf(room, member) == RoomMemberState.Ready);

    /// <summary>The sending starts under the lock, so that nobody gets an older state after a newer one, but nothing waits for it.</summary>
    private void Announce(OpenRoom room)
    {
        var changed = new RoomChanged(new Room(
            room.Code, room.Owner.Player, [.. room.Members.Select(member => new RoomMember(member.Summary, StateOf(room, member)))],
            room.Bots, CanStart(room)));
        foreach (var member in room.Members) _ = SendAsync(member.Player, changed);
    }

    private async Task SendAsync(PlayerId player, RoomChanged changed)
    {
        try
        {
            await notifier.SendAsync(player, changed);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The room was not sent to {Player}.", player);
        }
    }
}
