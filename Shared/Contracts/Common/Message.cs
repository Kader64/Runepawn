using System.Text.Json.Serialization;

namespace Runepawn.Contracts.Common;

public static class ProtocolVersion
{
    /// <summary>Podnosimy przy każdej zmianie, której starszy klient lub serwer nie zrozumie.</summary>
    public const int Current = 1;
}

/// <summary>
/// Baza każdego komunikatu REST i SignalR. Pole <c>version</c> musi być w JSON-ie.
/// Serwer odrzuca nieobsługiwaną wersję kodem <see cref="ErrorCode.UnsupportedVersion"/>.
/// </summary>
public abstract record Message
{
    [JsonRequired]
    public int Version { get; init; } = ProtocolVersion.Current;
}

/// <summary>Treść każdej odpowiedzi REST ze statusem 4xx lub 5xx.</summary>
public sealed record ErrorResponse(Error Error) : Message;
