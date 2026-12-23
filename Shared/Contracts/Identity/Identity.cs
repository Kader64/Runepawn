using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Identity;

/// <summary>
/// Klient sam losuje oba pola przy pierwszym uruchomieniu i trzyma je na urządzeniu. Nieznane
/// <paramref name="DeviceId"/> tworzy konto, a znane wymaga zgodnego sekretu.
/// </summary>
/// <param name="DeviceSecret">Co najmniej 32 losowe bajty w Base64. W bazie tylko jako skrót.</param>
public sealed record GuestLoginRequest(Guid DeviceId, string DeviceSecret) : Message
{
    // Sekrety nie mogą trafić do logów przez ToString().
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

/// <param name="RefreshToken">Jednorazowy. Każde odświeżenie zwraca nowy.</param>
public sealed record AuthResponse(
    PlayerId Player,
    string DisplayName,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken) : Message
{
    public override string ToString() => $"{nameof(AuthResponse)} {{ Player = {Player} }}";
}

/// <summary>Dane gracza widoczne dla innych.</summary>
public sealed record PlayerSummary(PlayerId Player, string DisplayName);

/// <summary>Implementuje Identity, woła Host.</summary>
public interface IIdentityService
{
    Task<Result<AuthResponse>> LoginAsGuestAsync(GuestLoginRequest request, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);

    /// <summary>Unieważnia token odświeżania. Konto i sekret urządzenia zostają.</summary>
    Task<Result> LogoutAsync(PlayerId player, LogoutRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Implementuje Identity, woła GameSession.</summary>
public interface IPlayerDirectory
{
    /// <summary>Zwraca <c>null</c>, gdy gracz nie istnieje.</summary>
    Task<PlayerSummary?> FindAsync(PlayerId player, CancellationToken cancellationToken = default);
}

/// <summary>
/// Sekcja konfiguracji <c>Jwt</c>, wspólna dla Identity (podpisuje) i Host (sprawdza). Algorytm: HS256.
/// </summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    /// <summary>Co najmniej 32 bajty w Base64. Tylko ze zmiennych środowiskowych, nigdy z repozytorium.</summary>
    public string SigningKey { get; set; } = "";
}
