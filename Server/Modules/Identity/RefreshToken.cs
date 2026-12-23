using System.Buffers;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Runepawn.Server.Identity;

/// <summary>
/// The session ID followed by a random secret, in Base64Url. The ID finds the session even when the secret is
/// outdated, which is how a reused token is recognized.
/// </summary>
internal sealed record RefreshToken(Guid Session, byte[] Secret)
{
    private const int IdBytes = 16;
    private const int SecretBytes = 32;

    public static RefreshToken CreateFor(Guid session) => new(session, RandomNumberGenerator.GetBytes(SecretBytes));

    /// <summary>The secret is random, not a password, so a fast hash is enough.</summary>
    public byte[] Hash => SHA256.HashData(Secret);

    public string Encode() => Base64Url.EncodeToString([.. Session.ToByteArray(), .. Secret]);

    public static RefreshToken? TryDecode(string text)
    {
        var bytes = new byte[IdBytes + SecretBytes];
        return text.Length == Base64Url.GetEncodedLength(bytes.Length)
            // Unlike TryDecodeFromChars, this does not throw on characters outside Base64Url.
            && Base64Url.DecodeFromChars(text, bytes, out _, out var length) == OperationStatus.Done && length == bytes.Length
            ? new RefreshToken(new Guid(bytes.AsSpan(0, IdBytes)), bytes[IdBytes..])
            : null;
    }

    // Secrets must not reach the logs through ToString().
    public override string ToString() => $"{nameof(RefreshToken)} {{ Session = {Session} }}";
}
