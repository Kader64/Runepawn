using System.Text.Json;

namespace Runepawn.Server.Matchmaking;

/// <summary>How long the module waits for players, from <c>Shared/Balance/matchmaking.json</c>.</summary>
/// <param name="StartNowAfterSeconds">From then on those who wait for four players can agree to start without the rest.</param>
/// <param name="BotsJoinAfterSeconds">Then bots take the free places of that match.</param>
/// <param name="RoomPlaceKeptMinutes">How long a player who lost the connection keeps the place in a room.</param>
internal sealed record MatchmakingTimes(double StartNowAfterSeconds, double BotsJoinAfterSeconds, double RoomPlaceKeptMinutes)
{
    private const string FileName = "matchmaking.json";

    public TimeSpan StartNowAfter { get; } = TimeSpan.FromSeconds(StartNowAfterSeconds);
    public TimeSpan BotsJoinAfter { get; } = TimeSpan.FromSeconds(BotsJoinAfterSeconds);
    public TimeSpan RoomPlaceKept { get; } = TimeSpan.FromMinutes(RoomPlaceKeptMinutes);

    public static MatchmakingTimes Load()
    {
        using var stream = typeof(MatchmakingTimes).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    public static MatchmakingTimes Parse(string json)
    {
        var times = JsonSerializer.Deserialize<MatchmakingTimes>(json, JsonSerializerOptions.Web)!;
        if (times.StartNowAfterSeconds <= 0 || times.BotsJoinAfterSeconds <= times.StartNowAfterSeconds || times.RoomPlaceKeptMinutes <= 0)
            throw new InvalidDataException($"{FileName}: all times must be above zero, and bots must join later than players can start now.");
        return times;
    }
}
