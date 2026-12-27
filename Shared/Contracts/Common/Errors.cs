using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Common;

/// <summary>Error codes shared by REST, SignalR and the interfaces. The client translates them into PL/EN text.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ErrorCode>))]
public enum ErrorCode
{
    // General
    Unknown,
    InvalidRequest,
    UnsupportedVersion,
    ServerUnavailable,

    // Identity
    Unauthorized,
    InvalidDeviceCredentials,
    InvalidRefreshToken,
    /// <summary>The name breaks the rules of <c>ChangeNameRequest</c>.</summary>
    InvalidName,
    /// <summary>The player has changed the name lately and must wait for <see cref="Error.RetryAfterMs"/>.</summary>
    NameChangeBlocked,

    // Loadout
    LoadoutIncomplete,
    LoadoutDuplicatePawn,
    PawnNotOwned,
    CommanderNotOwned,

    // Economy
    /// <summary>Unknown, not sold, or not offered to this player.</summary>
    NotForSale,
    AlreadyOwned,
    NotEnoughCurrency,
    /// <summary>The price is no longer the one the player saw, e.g. because a new day has started.</summary>
    PriceChanged,
    GiftAlreadyTaken,

    // Matchmaking
    AlreadyInQueue,
    NotInQueue,
    AlreadyInMatch,
    MatchCreationFailed,
    /// <summary>The player left matches too often and must wait for <see cref="Error.RetryAfterMs"/>.</summary>
    SearchBlocked,

    // Rooms
    /// <summary>No room has this code, or it is not a code at all.</summary>
    RoomNotFound,
    RoomFull,
    AlreadyInRoom,
    NotInRoom,
    NotRoomOwner,
    /// <summary>Not everyone in the room is ready, or somebody has just changed their loadout to an incomplete one.</summary>
    RoomNotReady,

    // Match
    MatchNotFound,
    NotMatchParticipant,
    MatchAlreadyEnded,
    NotYourTurn,
    IllegalAction,
    /// <summary>The action number refers to a decision the server has already made (e.g. after a timeout).</summary>
    StaleAction,

    // Client side only
    NoConnection,
}

/// <param name="Code">Code for programmatic handling.</param>
/// <param name="Detail">Description for developers. Never shown to the player.</param>
/// <param name="RetryAfterMs">Time until the same request can succeed, at the moment of sending. <c>null</c> when it is not a matter of time.</param>
public sealed record Error(ErrorCode Code, string? Detail = null, int? RetryAfterMs = null);

/// <summary>Result of an operation without data. A <c>null</c> <see cref="Error"/> means success.</summary>
public sealed record Result(Error? Error)
{
    public static readonly Result Ok = new((Error?)null);
    public static Result Fail(ErrorCode code, string? detail = null) => new(new Error(code, detail));

    public bool IsSuccess => Error is null;
}

/// <summary>Result of an operation: <see cref="Value"/> on success or <see cref="Error"/> on failure.</summary>
public sealed record Result<T> where T : class
{
    private Result(T? value, Error? error) => (Value, Error) = (value, error);

    public T? Value { get; }
    public Error? Error { get; }

    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(true, nameof(Value))]
    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value) => new(value, null);
    public static Result<T> Fail(ErrorCode code, string? detail = null) => Fail(new Error(code, detail));
    public static Result<T> Fail(Error error) => new(null, error);
}
