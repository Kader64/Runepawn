using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

/// <summary>
/// All matches in progress. They are kept in memory, so a server restart ends them without a result.
/// A finished match stays here until its result is saved.
/// </summary>
internal sealed class LiveMatches(
    MatchResults results, IServerEventBus events, IPlayerNotifier notifier, TimeProvider clock, MatchTiming timing,
    ILogger<LiveMatches> logger) : IDisposable
{
    private readonly Lock _lock = new();
    private readonly Dictionary<MatchId, LiveMatch> _matches = [];
    private readonly Dictionary<PlayerId, LiveMatch> _byPlayer = [];

    public LiveMatch? Find(MatchId match)
    {
        lock (_lock) return _matches.GetValueOrDefault(match);
    }

    /// <returns>The match the player can return to.</returns>
    public MatchId? FindActive(PlayerId player)
    {
        LiveMatch? match;
        lock (_lock) match = _byPlayer.GetValueOrDefault(player);
        return match?.CanReturn(player) == true ? match.Id : null;
    }

    /// <exception cref="InvalidOperationException">One of the players is already in a match.</exception>
    public void Start(MatchFlow flow)
    {
        var match = new LiveMatch(flow, clock, notifier, ended => _ = FinishAsync(ended), ReleaseAsync, logger);
        lock (_lock)
        {
            if (_matches.ContainsKey(match.Id) || match.Players.Any(_byPlayer.ContainsKey))
            {
                match.Dispose();
                throw new InvalidOperationException($"Match {match.Id} or one of its players is already playing.");
            }
            _matches.Add(match.Id, match);
            foreach (var player in match.Players) _byPlayer.Add(player, match);
        }
        match.Start();
    }

    public void Dispose()
    {
        lock (_lock)
            foreach (var match in _matches.Values) match.Dispose();
    }

    /// <summary>Call under the lock. A player who left may already be in another match.</summary>
    private void Remove(PlayerId player, LiveMatch match)
    {
        if (_byPlayer.GetValueOrDefault(player) == match) _byPlayer.Remove(player);
    }

    /// <summary>Lets a player who left play another match, while this one goes on.</summary>
    private Task ReleaseAsync(LiveMatch match, Leaver leaver)
    {
        lock (_lock) Remove(leaver.Player, match);
        return events.PublishAsync(
            new PlayerLeftMatch(match.Id, leaver.Player, leaver.HasFinished, leaver.AgainstPlayers, clock.GetUtcNow(), match.Mode));
    }

    private async Task FinishAsync(LiveMatch match)
    {
        // Leaves the lock of the match first.
        await Task.Yield();
        await match.Departures;

        var ending = match.Ending!;
        // The bots sit after the players.
        PlayerId?[] places = [.. ending.Places.Select(seat => seat < match.Players.Count ? match.Players[seat] : (PlayerId?)null)];
        var winner = places.FirstOrDefault();
        var endedAt = clock.GetUtcNow();
        try
        {
            using var limit = new CancellationTokenSource(timing.Save);
            await results.SaveAsync(
                new MatchResult(match.Id, match.Players, places, ending.Reason, match.StartedAt, endedAt), limit.Token);
        }
        catch (Exception exception)
        {
            // The players must be released anyway, or they could never search for a match again.
            logger.LogError(exception, "The result of match {Match} was not saved: {Reason}, winner {Winner}.",
                match.Id, ending.Reason, winner);
        }

        lock (_lock)
        {
            _matches.Remove(match.Id);
            foreach (var player in match.Players) Remove(player, match);
        }
        var (rounds, played) = match.Summary;
        await events.PublishAsync(new MatchCompleted(
            match.Id, match.Players, winner, ending.Reason, endedAt, places, match.Forfeiters,
            match.Mode, match.StartedAt, rounds, played));
    }
}
