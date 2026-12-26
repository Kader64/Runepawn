using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

/// <summary>Runs a <see cref="MatchFlow"/> in real time: calls it one at a time, wakes it up and sends its messages.</summary>
internal sealed class LiveMatch : IDisposable
{
    private readonly Lock _lock = new();
    private readonly MatchFlow _flow;
    private readonly TimeProvider _clock;
    private readonly IPlayerNotifier _notifier;
    private readonly Action<LiveMatch> _onEnded;
    private readonly Func<LiveMatch, Leaver, Task> _onLeft;
    private readonly ILogger _logger;
    private readonly long _created;
    private readonly ITimer _timer;

    /// <summary>The last message to each player. The next one waits for it, so that they arrive in order.</summary>
    private readonly Dictionary<PlayerId, Task> _sending;

    /// <param name="onEnded">Called once, under the lock, so it must return at once.</param>
    /// <param name="onLeft">Called for each player who left, one at a time and outside the lock.</param>
    public LiveMatch(
        MatchFlow flow, TimeProvider clock, IPlayerNotifier notifier, Action<LiveMatch> onEnded,
        Func<LiveMatch, Leaver, Task> onLeft, ILogger logger)
    {
        (_flow, _clock, _notifier, _onEnded, _onLeft, _logger) = (flow, clock, notifier, onEnded, onLeft, logger);
        Id = flow.Id;
        Players = flow.Players;
        Mode = flow.Mode;
        StartedAt = clock.GetUtcNow();
        _created = clock.GetTimestamp();
        _sending = Players.ToDictionary(player => player, _ => Task.CompletedTask);
        _timer = clock.CreateTimer(_ => Tick(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public MatchId Id { get; }
    public IReadOnlyList<PlayerId> Players { get; }
    public GameMode Mode { get; }
    public DateTimeOffset StartedAt { get; }

    /// <summary><c>null</c> while the match is running.</summary>
    public MatchEnded? Ending
    {
        get { lock (_lock) return _flow.Ending; }
    }

    /// <inheritdoc cref="MatchFlow.CanReturn"/>
    public bool CanReturn(PlayerId player)
    {
        lock (_lock) return _flow.CanReturn(player);
    }

    /// <inheritdoc cref="MatchFlow.Forfeiters"/>
    public IReadOnlyList<PlayerId> Forfeiters
    {
        get { lock (_lock) return _flow.Forfeiters; }
    }

    /// <summary>What only the flow knows about an ended match.</summary>
    public (int Rounds, IReadOnlyList<PlayerResult> Results) Summary
    {
        get { lock (_lock) return (_flow.Round, _flow.Results); }
    }

    /// <summary>Completes when everything about the players who have left so far is done.</summary>
    public Task Departures { get; private set; } = Task.CompletedTask;

    /// <summary>Tells the players that the match is ready and starts measuring the time.</summary>
    public void Start() => Run((_, _) => Result.Ok);

    /// <summary>Passes a player's request to the match.</summary>
    /// <param name="call">Gets the time since the match was created.</param>
    public Result Run(Func<MatchFlow, TimeSpan, Result> call)
    {
        lock (_lock)
        {
            var wasRunning = _flow.Ending is null;
            Result result;
            try
            {
                result = call(_flow, _clock.GetElapsedTime(_created));
            }
            catch (Exception exception)
            {
                // The state can be only partly updated, so the match cannot go on.
                _logger.LogError(exception, "Match {Match} was aborted.", Id);
                _flow.Abort();
                result = Result.Fail(ErrorCode.Unknown, "The match was aborted.");
            }

            foreach (var (player, message) in _flow.TakeMessages())
                _sending[player] = SendAsync(_sending[player], player, message);

            foreach (var leaver in _flow.TakeLeavers()) Departures = DepartAsync(Departures, leaver);

            if (_flow.NextTick is { } next) WakeUpAt(next);
            else if (wasRunning)
            {
                _timer.Dispose();
                _onEnded(this);
            }
            return result;
        }
    }

    public void Dispose() => _timer.Dispose();

    private void Tick() => Run((flow, now) =>
    {
        flow.Tick(now);
        return Result.Ok;
    });

    private void WakeUpAt(TimeSpan time)
    {
        // Rounded up, because a timer that fires a fraction of a millisecond early would find nothing to do.
        var delay = Math.Ceiling((time - _clock.GetElapsedTime(_created)).TotalMilliseconds);
        _timer.Change(TimeSpan.FromMilliseconds(Math.Max(0, delay)), Timeout.InfiniteTimeSpan);
    }

    private async Task DepartAsync(Task previous, Leaver leaver)
    {
        // Leaves the lock first.
        await Task.Yield();
        await previous;
        await _onLeft(this, leaver);
    }

    /// <summary>The match does not wait for this, so a player with a slow connection does not hold up the opponent.</summary>
    private async Task SendAsync(Task previous, PlayerId player, ServerMessage message)
    {
        await previous;
        try
        {
            await _notifier.SendAsync(player, message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Match {Match}: {Message} was not sent to {Player}.", Id, message.GetType().Name, player);
        }
    }
}
