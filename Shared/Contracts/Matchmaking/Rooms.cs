using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;

namespace Runepawn.Contracts.Matchmaking;

/// <summary>
/// A room for a match with friends. They join it with its code, and it stays open after the match, so that they can play again.
/// </summary>
/// <param name="Code">See <see cref="JoinRoomRequest"/>.</param>
/// <param name="Owner">Adds bots, removes players and starts the match. When they leave, the one who joined first takes over.</param>
/// <param name="Members">In the order in which they joined.</param>
/// <param name="Bots">Places taken by bots.</param>
/// <param name="CanStart">At least <see cref="MinPlaces"/> places are taken, and all players are ready.</param>
public sealed record Room(string Code, PlayerId Owner, IReadOnlyList<RoomMember> Members, int Bots, bool CanStart)
{
    /// <summary>Players and bots together.</summary>
    public const int Places = 4;
    /// <summary>Players and bots together, so the owner may also play only with bots.</summary>
    public const int MinPlaces = 2;
}

public sealed record RoomMember(PlayerSummary Player, RoomMemberState State);

[JsonConverter(typeof(JsonStringEnumConverter<RoomMemberState>))]
public enum RoomMemberState
{
    NotReady,
    /// <summary>The owner always is, because they start the match.</summary>
    Ready,
    /// <summary>Still in the last match of the room.</summary>
    Playing,
    /// <summary>Lost the connection. They keep their place for a few minutes.</summary>
    Away,
}

/// <summary>Opens a room with the player as its owner.</summary>
public sealed record CreateRoomRequest : Message;

/// <param name="Code"><see cref="CodeLength"/> of <see cref="CodeCharacters"/>, in any case.</param>
public sealed record JoinRoomRequest(string Code) : Message
{
    public const int CodeLength = 6;
    /// <summary>Without those that look alike: 0 and O, 1 and I.</summary>
    public const string CodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
}

public sealed record LeaveRoomRequest : Message;

/// <summary>Being ready needs a complete loadout. Every change of who is in the room, also of the bots, takes it back.</summary>
public sealed record SetReadyRequest(bool Ready) : Message;

/// <summary>Only for the owner.</summary>
/// <param name="Bots">How many places the bots take, from 0 to the number of places without players.</param>
public sealed record SetRoomBotsRequest(int Bots) : Message;

/// <summary>Only for the owner, about another player.</summary>
public sealed record RemoveFromRoomRequest(PlayerId Player) : Message;

/// <summary>Only for the owner, when <see cref="Room.CanStart"/>.</summary>
public sealed record StartRoomRequest : Message;

[JsonConverter(typeof(JsonStringEnumConverter<RoomExit>))]
public enum RoomExit
{
    Left,
    /// <summary>By the owner.</summary>
    Removed,
}

/// <summary>
/// The room as it is now. Sent by Matchmaking to everyone in it after every change, and to every player who connects, so that the
/// client knows it also after a lost connection.
/// </summary>
/// <param name="Room"><c>null</c> when the player is in no room.</param>
/// <param name="Exit">Why the player is no longer in the room, <c>null</c> when nothing has just happened.</param>
public sealed record RoomChanged(Room? Room, RoomExit? Exit = null) : ServerMessage;

/// <summary>
/// Rooms for matches with friends. Implemented by Matchmaking, called by Host. A player in a room cannot join the queue. The match
/// starts with <c>MatchFound</c>, like any other.
/// </summary>
public interface IRoomService
{
    Task<Result> CreateRoomAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result> JoinRoomAsync(PlayerId player, JoinRoomRequest request, CancellationToken cancellationToken = default);
    Task<Result> LeaveRoomAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result> SetReadyAsync(PlayerId player, SetReadyRequest request, CancellationToken cancellationToken = default);
    Task<Result> SetBotsAsync(PlayerId player, SetRoomBotsRequest request, CancellationToken cancellationToken = default);
    Task<Result> RemovePlayerAsync(PlayerId player, RemoveFromRoomRequest request, CancellationToken cancellationToken = default);
    Task<Result> StartRoomAsync(PlayerId player, CancellationToken cancellationToken = default);
}
