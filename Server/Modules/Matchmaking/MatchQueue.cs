using Runepawn.Contracts.Common;

namespace Runepawn.Server.Matchmaking;

/// <summary>
/// Knows what every player is doing: joining, waiting or playing. A player has only one entry, so they cannot be
/// in two matches at once. It is kept in memory, so a server restart clears it.
/// </summary>
internal sealed class MatchQueue
{
    private const int PlayersPerMatch = 2;

    private readonly Lock _lock = new();
    private readonly Dictionary<PlayerId, Entry> _entries = [];
    /// <summary>Players ready to be paired, the longest waiting first.</summary>
    private readonly List<PlayerId> _waiting = [];

    private enum Stage { Joining, Waiting, Playing }

    private readonly record struct Entry(Stage Stage, MatchId Match = default);

    /// <summary>
    /// Reserves a place while the loadout is being checked. The caller must then call <see cref="AddAndPair"/>
    /// or <see cref="AbandonJoin"/>. Until then nothing else changes this entry.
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

    /// <summary>Puts a joining player at the end of the queue.</summary>
    /// <returns>The new match, or <c>null</c> when there is no opponent yet.</returns>
    public (MatchId Match, IReadOnlyList<PlayerId> Players)? AddAndPair(PlayerId player)
    {
        lock (_lock)
        {
            _entries[player] = new Entry(Stage.Waiting);
            _waiting.Add(player);
            if (_waiting.Count < PlayersPerMatch) return null;

            var match = MatchId.New();
            var players = _waiting.GetRange(0, PlayersPerMatch);
            _waiting.RemoveRange(0, PlayersPerMatch);
            foreach (var paired in players) _entries[paired] = new Entry(Stage.Playing, match);
            return (match, players);
        }
    }

    /// <returns><c>false</c> when the player was not waiting. A joining or playing player is left alone.</returns>
    public bool RemoveWaiting(PlayerId player)
    {
        lock (_lock) return _waiting.Remove(player) && _entries.Remove(player);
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
}
