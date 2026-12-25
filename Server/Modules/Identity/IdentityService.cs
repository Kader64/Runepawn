using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Identity;

internal sealed partial class IdentityService(
    IdentityDatabase database, AccessTokens accessTokens, IServerEventBus events, TimeProvider clock) : IIdentityService
{
    /// <summary>From all players together, so that nobody can fill the database, even from many addresses.</summary>
    internal const int NewAccountsPerHour = 100;
    private static readonly TimeSpan NewAccountsWindow = TimeSpan.FromHours(1);

    private const int MinimumSecretBytes = 32;
    private const int MaximumSecretLength = 256;
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    private static readonly TimeSpan NameChangePause = TimeSpan.FromDays(1);

    /// <summary>Only letters that the font of the game has and that cannot pretend to be other ones.</summary>
    [GeneratedRegex(@"\A[A-Za-zĄĆĘŁŃÓŚŹŻąćęłńóśźż0-9]+( [A-Za-zĄĆĘŁŃÓŚŹŻąćęłńóśźż0-9]+)*\z")]
    private static partial Regex AllowedName { get; }

    private sealed record Account(PlayerId Player, string DisplayName, byte[] SecretHash, bool Announced);

    public async Task<Result<AuthResponse>> LoginAsGuestAsync(GuestLoginRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DeviceId == Guid.Empty || HashDeviceSecret(request.DeviceSecret) is not { } secretHash)
            return Result<AuthResponse>.Fail(ErrorCode.InvalidRequest,
                $"DeviceId must not be empty and DeviceSecret must be at least {MinimumSecretBytes} bytes in Base64.");

        var account = await FindAccountAsync(request.DeviceId, cancellationToken);
        if (account is null)
        {
            if (await CountNewAccountsAsync(cancellationToken) >= NewAccountsPerHour)
                return Result<AuthResponse>.Fail(ErrorCode.ServerUnavailable, "Too many new accounts in the last hour.");
            await TryCreateAccountAsync(request.DeviceId, secretHash, cancellationToken);
            // Read again, because a simultaneous login from the same device may have created the account first.
            account = await FindAccountAsync(request.DeviceId, cancellationToken)
                ?? throw new InvalidOperationException("The new account was not saved.");
        }

        if (!CryptographicOperations.FixedTimeEquals(account.SecretHash, secretHash))
            return Result<AuthResponse>.Fail(ErrorCode.InvalidDeviceCredentials);

        if (!account.Announced) await AnnounceAsync(account.Player);

        return Result<AuthResponse>.Ok(await StartSessionAsync(account, cancellationToken));
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (RefreshToken.TryDecode(request.RefreshToken) is not { } current)
            return Result<AuthResponse>.Fail(ErrorCode.InvalidRefreshToken);

        var next = RefreshToken.CreateFor(current.Session);
        var now = clock.GetUtcNow();
        await using (var command = Command(
            """
            UPDATE identity.sessions s SET token_hash = $3, expires_at = $4
            FROM identity.players p
            WHERE s.id = $1 AND s.token_hash = $2 AND s.expires_at > $5 AND p.id = s.player_id
            RETURNING p.id, p.display_name
            """, current.Session, current.Hash, next.Hash, now + SessionLifetime, now))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (await reader.ReadAsync(cancellationToken))
                return Result<AuthResponse>.Ok(CreateResponse(new PlayerId(reader.GetGuid(0)), reader.GetString(1), next));
        }

        // The session expired, or its token was already used and may be stolen. Either way nobody may continue it.
        await using var delete = Command("DELETE FROM identity.sessions WHERE id = $1", current.Session);
        await delete.ExecuteNonQueryAsync(cancellationToken);
        return Result<AuthResponse>.Fail(ErrorCode.InvalidRefreshToken);
    }

    public async Task<Result> LogoutAsync(PlayerId player, LogoutRequest request, CancellationToken cancellationToken = default)
    {
        // A token that no longer works counts as logged out, so the client can safely repeat the request.
        if (RefreshToken.TryDecode(request.RefreshToken) is not { } token) return Result.Ok;

        await using var command = Command(
            "DELETE FROM identity.sessions WHERE id = $1 AND player_id = $2", token.Session, player.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return Result.Ok;
    }

    public async Task<Result<ProfileResponse>> GetProfileAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        await using var command = Command(
            "SELECT display_name, created_at, name_changed_at FROM identity.players WHERE id = $1", player.Value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return Result<ProfileResponse>.Fail(ErrorCode.Unauthorized, "The account does not exist.");
        var wait = reader.IsDBNull(2) ? TimeSpan.Zero : reader.GetFieldValue<DateTimeOffset>(2) + NameChangePause - clock.GetUtcNow();
        return Result<ProfileResponse>.Ok(new ProfileResponse(
            reader.GetString(0), reader.GetFieldValue<DateTimeOffset>(1), (int)Math.Ceiling(Math.Max(0, wait.TotalMilliseconds))));
    }

    public async Task<Result<ProfileResponse>> ChangeNameAsync(
        PlayerId player, ChangeNameRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name;
        if (name.Length is < ChangeNameRequest.MinLength or > ChangeNameRequest.MaxLength || !AllowedName.IsMatch(name))
            return Result<ProfileResponse>.Fail(ErrorCode.InvalidName);

        var now = clock.GetUtcNow();
        // One statement, so that two requests at once cannot both change it.
        await using var command = Command(
            """
            UPDATE identity.players SET display_name = $2, name_changed_at = $3
            WHERE id = $1 AND display_name <> $2 AND (name_changed_at IS NULL OR name_changed_at <= $4)
            """, player.Value, name, now, now - NameChangePause);
        await command.ExecuteNonQueryAsync(cancellationToken);

        var profile = await GetProfileAsync(player, cancellationToken);
        return profile.Value is { } saved && saved.DisplayName != name
            ? Result<ProfileResponse>.Fail(new Error(ErrorCode.NameChangeBlocked, null, saved.NameChangeInMs))
            : profile;
    }

    private async Task<Account?> FindAccountAsync(Guid device, CancellationToken cancellationToken)
    {
        await using var command = Command(
            """
            SELECT p.id, p.display_name, d.secret_hash, p.registration_announced
            FROM identity.guest_devices d JOIN identity.players p ON p.id = d.player_id
            WHERE d.device_id = $1
            """, device);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new Account(new PlayerId(reader.GetGuid(0)), reader.GetString(1), reader.GetFieldValue<byte[]>(2), reader.GetBoolean(3))
            : null;
    }

    /// <summary>Simultaneous logins can pass the limit by a few accounts, which does no harm.</summary>
    private async Task<long> CountNewAccountsAsync(CancellationToken cancellationToken)
    {
        await using var command = Command(
            "SELECT count(*) FROM identity.players WHERE created_at > $1", clock.GetUtcNow() - NewAccountsWindow);
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    /// <summary>Does nothing when the device already has an account.</summary>
    private async Task TryCreateAccountAsync(Guid device, byte[] secretHash, CancellationToken cancellationToken)
    {
        var player = PlayerId.New();
        await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var insertPlayer = new NpgsqlCommand(
            "INSERT INTO identity.players (id, display_name, created_at) VALUES ($1, $2, $3)", connection, transaction)
        {
            Parameters = { new() { Value = player.Value }, new() { Value = NewGuestName() }, new() { Value = clock.GetUtcNow() } },
        };
        await insertPlayer.ExecuteNonQueryAsync(cancellationToken);

        await using var insertDevice = new NpgsqlCommand(
            """
            INSERT INTO identity.guest_devices (device_id, player_id, secret_hash) VALUES ($1, $2, $3)
            ON CONFLICT (device_id) DO NOTHING
            """, connection, transaction)
        {
            Parameters = { new() { Value = device }, new() { Value = player.Value }, new() { Value = secretHash } },
        };
        // Without a commit the unneeded player is rolled back.
        if (await insertDevice.ExecuteNonQueryAsync(cancellationToken) == 1) await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Runs to the end even when the client disconnects. If the server stops halfway, the next login announces the
    /// player again, so nobody is left without the starting content.
    /// </summary>
    private async Task AnnounceAsync(PlayerId player)
    {
        await events.PublishAsync(new PlayerRegistered(player), CancellationToken.None);
        await using var command = Command("UPDATE identity.players SET registration_announced = true WHERE id = $1", player.Value);
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private async Task<AuthResponse> StartSessionAsync(Account account, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var token = RefreshToken.CreateFor(Guid.NewGuid());

        await using var cleanup = Command(
            "DELETE FROM identity.sessions WHERE player_id = $1 AND expires_at <= $2", account.Player.Value, now);
        await cleanup.ExecuteNonQueryAsync(cancellationToken);
        await using var insert = Command(
            "INSERT INTO identity.sessions (id, player_id, token_hash, expires_at) VALUES ($1, $2, $3, $4)",
            token.Session, account.Player.Value, token.Hash, now + SessionLifetime);
        await insert.ExecuteNonQueryAsync(cancellationToken);

        return CreateResponse(account.Player, account.DisplayName, token);
    }

    private AuthResponse CreateResponse(PlayerId player, string displayName, RefreshToken refreshToken)
    {
        var (accessToken, expiresAt) = accessTokens.Create(player);
        return new AuthResponse(player, displayName, accessToken, expiresAt, refreshToken.Encode());
    }

    private NpgsqlCommand Command(string sql, params object[] parameters)
    {
        var command = database.Source.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.Add(new NpgsqlParameter { Value = parameter });
        return command;
    }

    private static string NewGuestName() => $"Guest{RandomNumberGenerator.GetInt32(100_000, 1_000_000)}";

    /// <summary>The secret is random, not a password, so a fast hash is enough. Returns <c>null</c> for a malformed or short secret.</summary>
    private static byte[]? HashDeviceSecret(string secret)
    {
        if (secret.Length > MaximumSecretLength) return null;
        var bytes = new byte[secret.Length];
        return Convert.TryFromBase64String(secret, bytes, out var length) && length >= MinimumSecretBytes
            ? SHA256.HashData(bytes.AsSpan(0, length))
            : null;
    }
}
