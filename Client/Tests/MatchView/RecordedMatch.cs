using System.IO.Compression;
using System.Text.Json;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>
/// A whole match recorded from GameRules, as one player received it: one ServerEnvelope in JSON per line.
/// The match of two contains every kind of event except AbilityBlocked and GameStarted, which is already part of the snapshot.
/// </summary>
internal static class RecordedMatch
{
    /// <param name="folder">Path of Client/Tests/MatchView on the disk.</param>
    /// <param name="seat">A match of 3 or 4 players is recorded only from seat 1.</param>
    public static IReadOnlyList<ServerMessage> Load(string folder, int seat, int players = 2)
    {
        var name = players == 2 ? $"recorded_match_seat{seat}" : $"recorded_match_of_{players}_seat{seat}";
        using var file = System.IO.File.OpenRead(System.IO.Path.Combine(folder, name + ".jsonl.gz"));
        using var reader = new System.IO.StreamReader(new GZipStream(file, CompressionMode.Decompress));
        var messages = new List<ServerMessage>();
        while (reader.ReadLine() is { } line)
            messages.Add(JsonSerializer.Deserialize<ServerEnvelope>(line, ContractsJson.Options)!.Message);
        return messages;
    }
}
