using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

internal enum SearchState
{
    Idle,
    Joining,
    Searching,
    Cancelling,
    /// <summary>The match screen is about to replace the menu.</summary>
    Found,
}

/// <summary>
/// One player's search for an opponent. Replies to calls and messages from the server come in any order,
/// so each of them only acts in the states where it still makes sense. Network reports a lost connection as SearchFailed.
/// </summary>
internal sealed class MatchSearch : IDisposable
{
    /// <summary>After this time the player is told that the search takes longer than usual. It still goes on.</summary>
    public static readonly TimeSpan SlowAfter = TimeSpan.FromSeconds(60);

    private readonly IMatchmakingClient _matchmaking;
    private readonly TimeProvider _time;
    private readonly IDisposable[] _subscriptions;
    private long? _startedAt;
    private bool _disposed;

    public MatchSearch(IMatchmakingClient matchmaking, IClientEventBus events, TimeProvider time)
    {
        (_matchmaking, _time) = (matchmaking, time);
        _subscriptions =
        [
            events.Subscribe<SearchStarted>(_ => OnStarted()),
            events.Subscribe<SearchProgress>(OnProgress),
            events.Subscribe<SearchCancelled>(_ => OnCancelled()),
            events.Subscribe<SearchFailed>(e => OnFailed(e.Error)),
            events.Subscribe<MatchReady>(_ => OnFound()),
        ];
    }

    public event Action? Changed;

    public SearchState State { get; private set; }

    /// <summary>Why the last search stopped, or why it could not be cancelled.</summary>
    public Error? Error { get; private set; }

    /// <summary>Zero until the server confirms that the search has started.</summary>
    public TimeSpan Elapsed => _startedAt is { } start ? _time.GetElapsedTime(start) : TimeSpan.Zero;

    /// <summary>What the player is looking for.</summary>
    public GameMode Mode { get; private set; }

    /// <summary>Who waits for the same match, in a search for more than one opponent.</summary>
    public SearchProgress? Progress { get; private set; }

    public bool IsSlow => Elapsed >= SlowAfter;

    /// <param name="bots">Number of opponents in <see cref="GameMode.BotMatch"/>.</param>
    public async Task StartAsync(GameMode mode, int bots = 0)
    {
        if (State != SearchState.Idle) return;
        (_startedAt, Mode, Progress) = (null, mode, null);
        Set(SearchState.Joining);

        var result = await _matchmaking.JoinQueueAsync(mode, mode == GameMode.BotMatch ? bots : 0);
        if (_disposed || State != SearchState.Joining) return;

        switch (result.Error?.Code)
        {
            case null or ErrorCode.AlreadyInQueue:
                OnStarted();
                break;
            case ErrorCode.AlreadyInMatch:
                OnFound();
                break;
            default:
                Set(SearchState.Idle, result.Error);
                break;
        }
    }

    public async Task CancelAsync()
    {
        if (State is not (SearchState.Joining or SearchState.Searching)) return;
        Set(SearchState.Cancelling);

        var result = await _matchmaking.LeaveQueueAsync();
        if (_disposed || State != SearchState.Cancelling) return;

        // Without a connection the server removes the player from the queue by itself.
        if (result.Error?.Code is null or ErrorCode.NotInQueue or ErrorCode.NoConnection)
        {
            Set(SearchState.Idle);
        }
        else
        {
            // Still in the queue, so a match may start at any moment. The player must see that.
            _startedAt ??= _time.GetTimestamp();
            Set(SearchState.Searching, result.Error);
        }
    }

    public void ClearError()
    {
        if (Error is not null) Set(State);
    }

    public void Dispose()
    {
        _disposed = true;
        foreach (var subscription in _subscriptions) subscription.Dispose();
    }

    private void OnStarted()
    {
        if (State is not (SearchState.Joining or SearchState.Searching)) return;
        _startedAt ??= _time.GetTimestamp();
        Set(SearchState.Searching);
    }

    private void OnProgress(SearchProgress progress)
    {
        if (State is not (SearchState.Joining or SearchState.Searching)) return;
        Progress = progress;
        Set(State, Error);
    }

    // A late message about an earlier search must not stop a new one.
    private void OnCancelled()
    {
        if (State == SearchState.Cancelling) Set(SearchState.Idle);
    }

    private void OnFailed(Error error)
    {
        if (State is SearchState.Joining or SearchState.Searching or SearchState.Cancelling) Set(SearchState.Idle, error);
    }

    // Also when idle: the server may have paired the player just before the cancellation reached it.
    private void OnFound()
    {
        if (State != SearchState.Found) Set(SearchState.Found);
    }

    private void Set(SearchState state, Error? error = null)
    {
        (State, Error) = (state, error);
        Changed?.Invoke();
    }
}
