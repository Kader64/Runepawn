using System.Text.Json;

namespace Runepawn.Server.Matchmaking;

/// <summary>
/// How long a player who leaves matches cannot search, from <c>Shared/Balance/leave-penalty.json</c>. It is counted from the
/// leaves each time, so a change of the file also applies to earlier leaves.
/// </summary>
internal sealed class LeavePenalty
{
    private const string FileName = "leave-penalty.json";

    private readonly TimeSpan _window;
    private readonly TimeSpan[] _blocks;

    private LeavePenalty(PenaltyFile file)
    {
        if (file.WindowHours <= 0) throw new InvalidDataException($"{FileName}: windowHours must be above zero.");
        if (file.BlockMinutes.Count == 0 || file.BlockMinutes.Any(minutes => minutes < 0))
            throw new InvalidDataException($"{FileName}: blockMinutes must have at least one number and none below zero.");
        _window = TimeSpan.FromHours(file.WindowHours);
        _blocks = [.. file.BlockMinutes.Select(minutes => TimeSpan.FromMinutes(minutes))];
    }

    /// <summary>Leaves older than this no longer matter.</summary>
    public TimeSpan Memory => _window + _blocks.Max();

    public static LeavePenalty Load()
    {
        using var stream = typeof(LeavePenalty).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    public static LeavePenalty Parse(string json) => new(JsonSerializer.Deserialize<PenaltyFile>(json, JsonSerializerOptions.Web)!);

    /// <returns>Time until the player can search, zero when they can already.</returns>
    public TimeSpan TimeLeft(IReadOnlyCollection<DateTimeOffset> leaves, DateTimeOffset now)
    {
        var left = leaves.Select(leave => leave + BlockAfter(leaves, leave) - now).DefaultIfEmpty().Max();
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <returns>The block that leaving a match now would bring.</returns>
    public TimeSpan Next(IReadOnlyCollection<DateTimeOffset> leaves, DateTimeOffset now) => BlockAfter([.. leaves, now], now);

    /// <summary>The block of a leave depends on how many there were in the window that ends with it.</summary>
    private TimeSpan BlockAfter(IReadOnlyCollection<DateTimeOffset> leaves, DateTimeOffset leave)
    {
        var count = leaves.Count(other => other <= leave && other > leave - _window);
        return _blocks[Math.Min(count, _blocks.Length) - 1];
    }

    private sealed record PenaltyFile(double WindowHours, IReadOnlyList<double> BlockMinutes);
}
