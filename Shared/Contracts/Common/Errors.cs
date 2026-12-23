using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Common;

/// <summary>Kody błędów wspólne dla REST, SignalR i interfejsów. Klient tłumaczy je na tekst PL/EN.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ErrorCode>))]
public enum ErrorCode
{
    // Ogólne
    Unknown,
    InvalidRequest,
    UnsupportedVersion,
    ServerUnavailable,

    // Identity
    Unauthorized,
    InvalidDeviceCredentials,
    InvalidRefreshToken,

    // Loadout
    LoadoutIncomplete,
    LoadoutDuplicatePawn,
    PawnNotOwned,
    CommanderNotOwned,

    // Matchmaking
    AlreadyInQueue,
    NotInQueue,
    AlreadyInMatch,
    MatchCreationFailed,

    // Mecz
    MatchNotFound,
    NotMatchParticipant,
    MatchAlreadyEnded,
    NotYourTurn,
    IllegalAction,
    /// <summary>Numer akcji dotyczy decyzji, którą serwer już rozstrzygnął (np. po upływie czasu).</summary>
    StaleAction,

    // Tylko po stronie klienta
    NoConnection,
}

/// <param name="Code">Kod do obsługi w programie.</param>
/// <param name="Detail">Opis dla programisty. Nie pokazujemy go graczowi.</param>
public sealed record Error(ErrorCode Code, string? Detail = null);

/// <summary>Wynik operacji bez danych. <see cref="Error"/> równe <c>null</c> oznacza sukces.</summary>
public sealed record Result(Error? Error)
{
    public static readonly Result Ok = new((Error?)null);
    public static Result Fail(ErrorCode code, string? detail = null) => new(new Error(code, detail));

    public bool IsSuccess => Error is null;
}

/// <summary>Wynik operacji: <see cref="Value"/> przy sukcesie albo <see cref="Error"/> przy porażce.</summary>
public sealed record Result<T> where T : class
{
    private Result(T? value, Error? error) => (Value, Error) = (value, error);

    public T? Value { get; }
    public Error? Error { get; }

    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(true, nameof(Value))]
    [System.Diagnostics.CodeAnalysis.MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value) => new(value, null);
    public static Result<T> Fail(ErrorCode code, string? detail = null) => new(null, new Error(code, detail));
}
