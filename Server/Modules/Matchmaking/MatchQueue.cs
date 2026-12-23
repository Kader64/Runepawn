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
internal sealed class MatchQueue(IPlayerNotifier notifier, ILogger<MatchQueue> logger)
{
    /// <summary>People only. In a bot match nobody has to wait.</summary>
    private static readonly IReadOnlyDictionary<GameMode, int> PlayersPerMatch = new Dictionary<GameMode, int>
    {
        [GameMode.Duel1v1] = 2,
        [GameMode.FourPlayers] = 4,
        [GameMode.BotMatch] = 1,
    };

    private readonly Lock _lock = new();
    private readonly Dictionary<PlayerId, Entry> _entries = [];
    /// <summary>Players ready to be paired, the longest waiting first.</summary>
    private readonly Dictionary<GameMode, List<PlayerSummary>> _waiting = PlayersPerMatch.Keys.ToDictionary(mode => mode, _ => new List<PlayerSummary>());

    private enum Stage { Joining, Waiting, Playing }

    private readonly record struct Entry(Stage Stage, MatchId Match = default);

    public static bool Knows(GameMode mode) => PlayersPerMatch.ContainsKey(mode);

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

    /// <summary>Puts a joining player at the end of the queue for the mode.</summary>
    /// <returns>The new match, or <c>null</c> when it still needs players.</returns>
    public MatchFound? AddAndPair(PlayerSummary player, JoinQueueRequest request)
    {
        lock (_lock)
        {
            var (mode, waiting) = (request.Mode, _waiting[request.Mode]);
            _entries[player.Player] = new Entry(Stage.Waiting);
            waiting.Add(player);
            if (waiting.Count < PlayersPerMatch[mode])
            {
                AnnounceProgress(mode);
                return null;
            }

            var match = MatchId.New();
            PlayerId[] players = [.. waiting.Select(paired => paired.Player)];
            waiting.Clear();
            foreach (var paired in players) _entries[paired] = new Entry(Stage.Playing, match);
            return new MatchFound(match, players, mode, request.Bots);
        }
    }

    /// <returns><c>false</c> when the player was not waiting. A joining or playing player is left alone.</returns>
    public bool RemoveWaiting(PlayerId player)
    {
        lock (_lock)
        {
            foreach (var (mode, waiting) in _waiting)
            {
                if (waiting.RemoveAll(other => other.Player == player) == 0) continue;
                _entries.Remove(player);
                AnnounceProgress(mode);
                return true;
            }
            return false;
        }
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

    /// <summary>
    /// Tells everyone who waits for a bigger match who is there. The sending starts under the lock, so that nobody gets an older list
    /// after a newer one or after the match, but the queue does not wait for it.
    /// </summary>
    private void AnnounceProgress(GameMode mode)
    {
        if (PlayersPerMatch[mode] <= 2) return;
        var progress = new SearchProgress([.. _waiting[mode]], PlayersPerMatch[mode]);
        foreach (var player in _waiting[mode]) _ = SendAsync(player.Player, progress);
    }

    private async Task SendAsync(PlayerId player, SearchProgress progress)
    {
        try
        {
            await notifier.SendAsync(player, progress);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The progress of the search was not sent to {Player}.", player);
        }
    }
}
