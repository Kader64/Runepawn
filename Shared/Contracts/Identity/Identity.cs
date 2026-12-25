using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Identity;

/// <summary>
/// The client generates both fields randomly on first launch and keeps them on the device. An unknown
/// <paramref name="DeviceId"/> creates an account, a known one requires the matching secret.
/// </summary>
/// <param name="DeviceSecret">At least 32 random bytes in Base64. Stored in the database only as a hash.</param>
public sealed record GuestLoginRequest(Guid DeviceId, string DeviceSecret) : Message
{
    // Secrets must not reach the logs through ToString().
    public override string ToString() => $"{nameof(GuestLoginRequest)} {{ DeviceId = {DeviceId} }}";
}

public sealed record RefreshTokenRequest(string RefreshToken) : Message
{
    public override string ToString() => nameof(RefreshTokenRequest);
}

public sealed record LogoutRequest(string RefreshToken) : Message
{
    public override string ToString() => nameof(LogoutRequest);
}

/// <param name="RefreshToken">Single use. Every refresh returns a new one.</param>
public sealed record AuthResponse(
    PlayerId Player,
    string DisplayName,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken) : Message
{
    public override string ToString() => $"{nameof(AuthResponse)} {{ Player = {Player} }}";
}

/// <param name="NameChangeInMs">Time until the player can change the name, at the moment of sending. 0 when they can do it now.</param>
public sealed record ProfileResponse(string DisplayName, DateTimeOffset JoinedAt, int NameChangeInMs) : Message;

/// <param name="Name">
/// From <see cref="MinLength"/> to <see cref="MaxLength"/> characters: letters without accents, Polish letters, digits, and single spaces
/// inside. Names are not unique.
/// </param>
public sealed record ChangeNameRequest(string Name) : Message
{
    public const int MinLength = 3;
    public const int MaxLength = 14;
}

/// <summary>Player data visible to others.</summary>
public sealed record PlayerSummary(PlayerId Player, string DisplayName);

/// <summary>Implemented by Identity, called by Host.</summary>
public interface IIdentityService
{
    Task<Result<AuthResponse>> LoginAsGuestAsync(GuestLoginRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    /// <summary>Revokes the refresh token. The account and the device secret remain.</summary>
    Task<Result> LogoutAsync(PlayerId player, LogoutRequest request, CancellationToken cancellationToken = default);

    Task<Result<ProfileResponse>> GetProfileAsync(PlayerId player, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns <see cref="ErrorCode.InvalidName"/> or <see cref="ErrorCode.NameChangeBlocked"/> when it is refused. The current name again
    /// changes nothing and does not count. A match in progress keeps the old name.
    /// </summary>
    Task<Result<ProfileResponse>> ChangeNameAsync(PlayerId player, ChangeNameRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Implemented by Identity, called by GameSession and Matchmaking.</summary>
public interface IPlayerDirectory
{
    /// <summary>Returns <c>null</c> when the player does not exist.</summary>
    Task<PlayerSummary?> FindAsync(PlayerId player, CancellationToken cancellationToken = default);
}

/// <summary>
/// The <c>Jwt</c> configuration section, shared by Identity (signs) and Host (validates). Algorithm: HS256.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    /// <summary>At least 32 bytes in Base64. Only from environment variables, never from the repository.</summary>
    public string SigningKey { get; set; } = "";
}
