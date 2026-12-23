using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Common;

public static class ProtocolVersion
{
    /// <summary>Raise it with every change that an older client or server would not understand.</summary>
    public const int Current = 1;
}

/// <summary>
/// Base of every REST and SignalR message. The <c>version</c> field must be present in the JSON.
/// The server rejects an unsupported version with <see cref="ErrorCode.UnsupportedVersion"/>.
/// </summary>
public abstract record Message
{
    [JsonRequired]
    public int Version { get; init; } = ProtocolVersion.Current;
}

/// <summary>Body of every REST response with a 4xx or 5xx status.</summary>
public sealed record ErrorResponse(Error Error) : Message;
