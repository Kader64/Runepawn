using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

/// <summary>
/// Knows what every player is doing: joining, waiting or playing. A player has only one entry, so they cannot be
/// in two matches at once. It is kept in memory, so a server restart clears it.
/// </summary>
internal sealed class MatchQueue : IDisposable
{
    private readonly IPlayerNotifier _notifier;
    private readonly IServerEventBus _events;
    private readonly TimeProvider _clock;
    private readonly MatchmakingTimes _times;
    private readonly ILogger<MatchQueue> _logger;

    private readonly Lock _lock = new();
    private readonly Dictionary<PlayerId, Entry> _entries = [];
    private readonly Dictionary<GameMode, Line> _lines;

    public MatchQueue(IPlayerNotifier notifier, IServerEventBus events, TimeProvider clock, MatchmakingTimes times, ILogger<MatchQueue> logger)
    {
        (_notifier, _events, _clock, _times, _logger) = (notifier, events, clock, times, logger);
        _lines = new Line[] { new(GameMode.Duel1v1, 2), new(GameMode.FourPlayers, 4), new(GameMode.BotMatch, 1) }.ToDictionary(line => line.Mode);
        foreach (var line in _lines.Values.Where(line => line.CanStartEarly))
            line.Timer = clock.CreateTimer(_ => Tick(line), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    private enum Stage { Joining, Waiting, Playing }

    private readonly record struct Entry(Stage Stage, MatchId Match = default);

    private sealed record Waiting(PlayerSummary Summary, long Since)
    {
        public PlayerId Player => Summary.Player;
        public bool AgreesToStart { get; set; }
    }

    /// <summary>Those who wait for a match of one mode.</summary>
    /// <param name="Size">People only. In a bot match nobody has to wait.</param>
    private sealed record Line(GameMode Mode, int Size)
    {
        /// <summary>The longest waiting first.</summary>
        public List<Waiting> Players { get; } = [];
        /// <summary>A bigger match can start with fewer players, and bots can fill it.</summary>
        public bool CanStartEarly => Size > 2;
        public ITimer? Timer { get; set; }
    }

    public static bool Knows(GameMode mode) => mode is GameMode.Duel1v1 or GameMode.FourPlayers or GameMode.BotMatch;

    /// <summary>
    /// Reserves a place while the loadout is being checked, or while the player enters a room. The caller must then call
    /// <see cref="AddAndPair"/> or <see cref="AbandonJoin"/>. Until then nothing else changes this entry.
    /// </summary>
    /// <returns>The reason for refusal or <c>null</c>.</returns>
    public ErrorCode? TryBeginJoin(PlayerId player)
    {
        lock (_lock)
        {
            if (_entries.TryAdd(player, new Entry(Stage.Joining))) return null;
            return _entries[player].Stage == Stage.Playing ? ErrorCode.AlreadyInMatch : ErrorCode.AlreadyInQueue;
        }
    }

    public void AbandonJoin(PlayerId player)
    {
        lock (_lock) _entries.Remove(player);
    }

    /// <summary>Puts a joining player at the end of the queue for the mode.</summary>
    /// <returns>The new match, or <c>null</c> when it still needs players.</returns>
    public MatchFound? AddAndPair(PlayerSummary player, JoinQueueRequest request)
    {
        lock (_lock)
        {
            var line = _lines[request.Mode];
            _entries[player.Player] = new Entry(Stage.Waiting);
            line.Players.Add(new Waiting(player, _clock.GetTimestamp()));
            if (line.Players.Count >= line.Size) return Pair(line, line.Mode, request.Bots);

            Update(line);
            return null;
        }
    }

    /// <summary>The player agrees to play with those who already wait. The last one to agree starts the match.</summary>
    /// <returns>The reason for refusal or <c>null</c>.</returns>
    public ErrorCode? AgreeToStart(PlayerId player)
    {
        lock (_lock)
        {
            foreach (var line in _lines.Values)
            {
                if (line.Players.Find(waiting => waiting.Player == player) is not { } own) continue;
                if (!IsStartOffered(line)) return ErrorCode.InvalidRequest;
                if (own.AgreesToStart) return null;
                own.AgreesToStart = true;
                Update(line);
                return null;
            }
            return ErrorCode.NotInQueue;
        }
    }

    /// <returns><c>false</c> when the player was not waiting. A joining or playing player is left alone.</returns>
    public bool RemoveWaiting(PlayerId player)
    {
        lock (_lock)
        {
            foreach (var line in _lines.Values)
            {
                if (line.Players.RemoveAll(other => other.Player == player) == 0) continue;
                _entries.Remove(player);
                Update(line);
                return true;
            }
            return false;
        }
    }

    /// <summary>Marks players from a room as playing, unless one of them is already doing something else.</summary>
    public bool TryStart(MatchId match, IReadOnlyList<PlayerId> players)
    {
        lock (_lock)
        {
            if (players.Any(_entries.ContainsKey)) return false;
            foreach (var player in players) _entries[player] = new Entry(Stage.Playing, match);
            return true;
        }
    }

    public bool IsPlaying(PlayerId player)
    {
        lock (_lock) return _entries.TryGetValue(player, out var entry) && entry.Stage == Stage.Playing;
    }

    /// <summary>Lets the players of a finished match search again.</summary>
    /// <returns>Players who were still in this match.</returns>
    public IReadOnlyList<PlayerId> EndMatch(MatchId match, IReadOnlyList<PlayerId> players)
    {
        var playing = new Entry(Stage.Playing, match);
        lock (_lock)
            return [.. players.Where(player =>
                _entries.TryGetValue(player, out var entry) && entry == playing && _entries.Remove(player))];
    }

    public void Dispose()
    {
        foreach (var line in _lines.Values) line.Timer?.Dispose();
    }

    private void Tick(Line line)
    {
        lock (_lock) Update(line);
    }

    /// <summary>
    /// Call under the lock after every change of a line and when its timer fires. Starts a match that does not have to wait for more
    /// players, or tells everyone what they wait for.
    /// </summary>
    private void Update(Line line)
    {
        if (!line.CanStartEarly) return;
        if (line.Players.Count == 0)
        {
            line.Timer!.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            return;
        }

        var waited = LongestWait(line);
        if (waited >= _times.BotsJoinAfter)
        {
            var bots = line.Size - line.Players.Count;
            // Without another player it is a match against bots, with its rewards and statistics.
            Publish(Pair(line, line.Players.Count == 1 ? GameMode.BotMatch : line.Mode, bots));
        }
        else if (IsStartOffered(line) && line.Players.All(waiting => waiting.AgreesToStart))
        {
            Publish(Pair(line, line.Players.Count == 2 ? GameMode.Duel1v1 : line.Mode, bots: 0));
        }
        else
        {
            AnnounceProgress(line, waited);
            var next = (waited < _times.StartNowAfter ? _times.StartNowAfter : _times.BotsJoinAfter) - waited;
            // Rounded up, because a timer that fires a fraction of a millisecond early would find nothing to do.
            line.Timer!.Change(TimeSpan.FromMilliseconds(Math.Ceiling(next.TotalMilliseconds)), Timeout.InfiniteTimeSpan);
        }
    }

    private TimeSpan LongestWait(Line line) => _clock.GetElapsedTime(line.Players[0].Since);

    private bool IsStartOffered(Line line) =>
        line.CanStartEarly && line.Players.Count > 1 && LongestWait(line) >= _times.StartNowAfter;

    /// <summary>Call under the lock. Makes a match of all who wait in the line.</summary>
    private MatchFound Pair(Line line, GameMode mode, int bots)
    {
        var match = MatchId.New();
        PlayerId[] players = [.. line.Players.Select(paired => paired.Player)];
        line.Players.Clear();
        line.Timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        foreach (var paired in players) _entries[paired] = new Entry(Stage.Playing, match);
        return new MatchFound(match, players, mode, bots);
    }

    /// <summary>
    /// The sending starts under the lock, so that nobody gets an older list after a newer one or after the match, but the queue does
    /// not wait for it.
    /// </summary>
    private void AnnounceProgress(Line line, TimeSpan waited)
    {
        var progress = new SearchProgress(
            [.. line.Players.Select(waiting => waiting.Summary)], line.Size,
            IsStartOffered(line) ? [.. line.Players.Where(waiting => waiting.AgreesToStart).Select(waiting => waiting.Player)] : null,
            (int)Math.Ceiling((_times.BotsJoinAfter - waited).TotalMilliseconds));
        foreach (var waiting in line.Players) _ = SendAsync(waiting.Player, progress);
    }

    private async Task SendAsync(PlayerId player, SearchProgress progress)
    {
        try
        {
            await _notifier.SendAsync(player, progress);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The progress of the search was not sent to {Player}.", player);
        }
    }

    /// <summary>For a match that nobody's request waits for. Leaves the lock first.</summary>
    private void Publish(MatchFound found) => _ = Task.Run(async () =>
    {
        try
        {
            await _events.PublishAsync(found);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Match {Match} was not announced.", found.Match);
        }
    });
}
