using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Runepawn.Contracts.Identity;
using File = System.IO.File;
using Path = System.IO.Path;

namespace Runepawn.Client.Network;

/// <param name="Player">The player who logged in and has not logged out, or <c>null</c>.</param>
internal sealed record SavedAccount(Guid DeviceId, string DeviceSecret, PlayerSummary? Player)
{
    // The secret must not reach the logs through ToString().
    public override string ToString() => $"{nameof(SavedAccount)} {{ DeviceId = {DeviceId} }}";
}

[JsonSerializable(typeof(SavedAccount))]
internal sealed partial class AccountJsonContext : JsonSerializerContext;

/// <summary>
/// Keeps the device id and secret in a file. Losing them means losing the guest account, so the file is replaced
/// in one step and a damaged one is set aside instead of being overwritten. Tokens are never written to disk.
/// </summary>
internal sealed class AccountStore(NetworkOptions options)
{
    private const int SecretBytes = 32;

    /// <summary>Returns <c>null</c> when there is no account yet or the file is damaged.</summary>
    /// <exception cref="System.IO.IOException">The file exists but cannot be read now.</exception>
    public SavedAccount? Load()
    {
        if (!File.Exists(options.AccountFile)) return null;
        try
        {
            var account = JsonSerializer.Deserialize(File.ReadAllText(options.AccountFile), AccountJsonContext.Default.SavedAccount);
            if (account is { DeviceSecret.Length: > 0 } && account.DeviceId != Guid.Empty) return account;
        }
        catch (JsonException)
        {
            // Handled below, together with a file that is valid JSON but has no account in it.
        }
        File.Move(options.AccountFile, options.AccountFile + ".damaged", overwrite: true);
        return null;
    }

    public SavedAccount LoadOrCreate()
    {
        if (Load() is { } saved) return saved;
        var created = new SavedAccount(
            Guid.NewGuid(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(SecretBytes)), Player: null);
        // Saved before the first login. Otherwise a crash after it would leave an account nobody can enter.
        Save(created);
        return created;
    }

    public void Save(SavedAccount account)
    {
        System.IO.Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(options.AccountFile))!);
        var temporary = options.AccountFile + ".new";
        var file = new System.IO.FileStreamOptions
        {
            Mode = System.IO.FileMode.Create,
            Access = System.IO.FileAccess.Write,
        };
        if (!OperatingSystem.IsWindows())
            file.UnixCreateMode = System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite;

        using (var stream = new System.IO.FileStream(temporary, file))
        {
            JsonSerializer.Serialize(stream, account, AccountJsonContext.Default.SavedAccount);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, options.AccountFile, overwrite: true);
    }
}
