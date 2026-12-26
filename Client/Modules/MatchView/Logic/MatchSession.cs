using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Runs one match on the client: enters it, plays server messages one after another, and sends the player's actions.
/// It never changes the state by itself. Main thread only.
/// </summary>
/// <param name="movesAlone">The player wants the only possible move to be made for them.</param>
/// <param name="now">Milliseconds of a clock that never goes back.</param>
internal sealed class MatchSession(
    IMatchClient client,
    ILoadoutClient? loadouts,
    IClientEventBus events,
    IMatchStage stage,
    IMatchHud hud,
    Action leave,
    Func<bool> movesAlone,
    Func<long> now) : IDisposable
{
    /// <summary>A message with the time it arrived, because the server counts the turn from there.</summary>
    private sealed record Received(ServerMessage Message, long At);

    private readonly List<IDisposable> _subscriptions = [];
    private readonly Queue<Received> _queue = new();
    private readonly CancellationTokenSource _closing = new();

    private EventPlayer? _player;
    private CatalogResponse? _catalog;
    private CancellationTokenSource _playback = new();
    private bool _isPlaying;
    private bool _isIntroPlaying;

    private MatchId? _match;
    private int _viewerSeat;
    /// <summary>The last event that was queued. <c>null</c> until a snapshot arrives: updates before it make no sense.</summary>
    private long? _lastEvent;
    private bool _introShown;
    private bool _ended;
    /// <summary>Set while the scene at the end plays.</summary>
    private CancellationTokenSource? _ending;
    /// <summary>The player is leaving, so the result of the match is no longer shown.</summary>
    private bool _leaving;
    private bool _wasOffline;

    private GameView? _view;
    private ActionPrompt? _prompt;
    private long _turnEndsAt;
    /// <summary>Number of the decision that is on its way to the server.</summary>
    private long? _sending;
    private bool _warned;

    public async Task StartAsync()
    {
        On<MatchSnapshot>(m => m.Match, OnSnapshot);
        On<MatchUpdate>(m => m.Match, OnUpdate);
        On<MatchEnded>(m => m.Match, OnEnded);
        On<InactivityWarning>(m => m.Match, OnWarning);
        On<SeatControlChanged>(m => m.Match, OnControlChanged);
        _subscriptions.Add(events.Subscribe<ConnectionStateChanged>(e => OnConnection(e.State)));

        _ = LoadCatalogAsync();
        await EnterAsync();
    }

    /// <summary>Finds the player's match and joins it. Also the Try again button.</summary>
    public async Task EnterAsync()
    {
        hud.ShowProblem(null);
        var active = await client.GetActiveMatchAsync(_closing.Token);
        if (_closing.IsCancellationRequested) return;
        if (active.Error is { } error)
        {
            hud.ShowProblem(MatchProblem.LoadFailed, error.Code);
            return;
        }
        if (active.Value!.Match is not { } match)
        {
            GoToMenu();
            return;
        }

        _match = match;
        await JoinAsync();
    }

    public async Task SubmitAsync(GameAction action)
    {
        if (_match is not { } match || _prompt is not { } prompt || !CanAct) return;

        _sending = prompt.ActionNumber;
        ShowState();
        // The player is clearly back, so they should not have to press the button as well.
        if (_warned) _ = ConfirmPresenceAsync();

        var result = await client.SubmitActionAsync(match, prompt.ActionNumber, action, _closing.Token);
        if (_closing.IsCancellationRequested) return;
        if (_sending == prompt.ActionNumber) _sending = null;

        var isCurrent = _prompt?.ActionNumber == prompt.ActionNumber;
        switch (result.Error?.Code)
        {
            // The events come in a separate message, which may already be here with the next decision.
            case null:
            case ErrorCode.StaleAction:
                if (isCurrent) _prompt = null;
                break;
            case ErrorCode.NoConnection:
            case ErrorCode.ServerUnavailable:
                // Repeating the same number is safe: the server runs it only once.
                break;
            case ErrorCode.MatchNotFound:
            case ErrorCode.MatchAlreadyEnded:
                await CheckStillActiveAsync();
                break;
            default:
                // The client and the server disagree, so take the state from the server.
                if (isCurrent) _prompt = null;
                await ResyncAsync();
                break;
        }

        if (result.Error is { } error && !_ended) hud.ShowError(error.Code);
        ShowState();
    }

    public async Task ConfirmPresenceAsync()
    {
        if (_match is not { } match) return;
        var result = await client.ConfirmPresenceAsync(match, _closing.Token);
        if (_closing.IsCancellationRequested) return;
        if (result.Error is { } error)
        {
            // The player came back too late.
            if (error.Code is ErrorCode.MatchNotFound or ErrorCode.MatchAlreadyEnded) await CheckStillActiveAsync();
            else hud.ShowError(error.Code);
            return;
        }
        HideWarning();
    }

    /// <summary>Leaves the match for good and goes back to the menu.</summary>
    public async Task LeaveAsync()
    {
        if (_match is not { } match || _ended || _leaving) return;

        _leaving = true;
        var result = await client.LeaveMatchAsync(match, _closing.Token);
        if (_closing.IsCancellationRequested) return;
        if (result.Error?.Code is null or ErrorCode.MatchAlreadyEnded or ErrorCode.MatchNotFound)
        {
            _ended = true;
            leave();
            return;
        }

        _leaving = false;
        hud.ShowError(result.Error.Code);
        // The end of the match may have come in the meantime.
        await CheckStillActiveAsync();
    }

    /// <summary>Everybody else has left. The result comes in <see cref="MatchEnded"/>, like after any other match.</summary>
    public async Task FinishAsync()
    {
        if (_match is not { } match || _ended) return;
        var result = await client.LeaveMatchAsync(match, _closing.Token);
        if (_closing.IsCancellationRequested || _ended || result.Error is not { } error) return;
        if (error.Code is not (ErrorCode.MatchAlreadyEnded or ErrorCode.MatchNotFound)) hud.ShowError(error.Code);
        await CheckStillActiveAsync();
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions) subscription.Dispose();
        _closing.Cancel();
        _playback.Cancel();
        _queue.Clear();
    }

    private bool CanAct => !_ended && !_isPlaying && _queue.Count == 0 && _lastEvent is not null
        && _prompt is not null && _prompt.ActionNumber != _sending;

    private void On<T>(Func<T, MatchId> match, Action<T> handler) where T : ServerMessage =>
        _subscriptions.Add(events.Subscribe<T>(message =>
        {
            if (match(message) == _match && !_ended) handler(message);
        }));

    private async Task LoadCatalogAsync()
    {
        if (loadouts is null) return;
        var catalog = await loadouts.GetCatalogAsync(_closing.Token);
        if (_closing.IsCancellationRequested || catalog.Value is not { } value) return;
        _catalog = value;
        hud.ShowCatalog(value);
    }

    private async Task JoinAsync()
    {
        var joined = await client.JoinMatchAsync(_match!.Value, _closing.Token);
        if (_closing.IsCancellationRequested || _ended) return;
        switch (joined.Error?.Code)
        {
            case null:
            // Network keeps trying by itself, and the snapshot comes once it succeeds.
            case ErrorCode.NoConnection:
                break;
            case ErrorCode.MatchNotFound:
            case ErrorCode.MatchAlreadyEnded:
                GoToMenu();
                break;
            case { } code:
                hud.ShowProblem(MatchProblem.LoadFailed, code);
                break;
        }
    }

    private Task ResyncAsync()
    {
        _lastEvent = null;
        return JoinAsync();
    }

    private void OnSnapshot(MatchSnapshot snapshot)
    {
        // The snapshot replaces everything, including animations of older messages.
        _playback.Cancel();
        _playback = new CancellationTokenSource();
        _queue.Clear();
        _isIntroPlaying = false;

        _viewerSeat = snapshot.View.ViewerSeat;
        _lastEvent = snapshot.LastEventNumber;
        _sending = null;
        _view = null;
        hud.ShowProblem(null);
        hud.ShowSeats(snapshot.Seats, _viewerSeat, snapshot.Mode == GameMode.Friends);
        if (snapshot.Seats.FirstOrDefault(s => s.Seat == _viewerSeat)?.Controller == SeatController.Player) HideWarning();

        _queue.Enqueue(new Received(snapshot, now()));
        _ = PlayQueueAsync(_playback.Token);
    }

    private void OnUpdate(MatchUpdate update)
    {
        if (_lastEvent is not { } last) return;

        var lastInUpdate = update.FirstEventNumber + update.Events.Count - 1;
        if (lastInUpdate <= last) return;
        if (update.FirstEventNumber > last + 1)
        {
            _ = ResyncAsync();
            return;
        }

        var known = (int)(last + 1 - update.FirstEventNumber);
        if (known > 0) update = update with { FirstEventNumber = last + 1, Events = [.. update.Events.Skip(known)] };
        _lastEvent = lastInUpdate;
        Enqueue(update);
    }

    private void OnEnded(MatchEnded ended)
    {
        if (!_leaving) Enqueue(ended);
    }

    private void Enqueue(ServerMessage message)
    {
        _queue.Enqueue(new Received(message, now()));
        if (_isPlaying) stage.SetSpeed(PlaybackSpeed);
        else _ = PlayQueueAsync(_playback.Token);
    }

    private async Task PlayQueueAsync(CancellationToken cancellation)
    {
        _isPlaying = true;
        try
        {
            while (_queue.TryDequeue(out var received))
            {
                stage.SetSpeed(PlaybackSpeed);
                switch (received.Message)
                {
                    case MatchSnapshot snapshot:
                        stage.ShowState(snapshot.View);
                        hud.ShowActiveSeat(snapshot.View.ActiveSeat);
                        Apply(snapshot.View, snapshot.Prompt, received.At + snapshot.TurnTimeLeftMs);
                        if (IsNewMatch(snapshot.View)) await PlayIntroAsync(snapshot.View.ActiveSeat, cancellation);
                        else hud.UncoverBoard();
                        _introShown = true;
                        break;

                    case MatchUpdate update:
                        // Old actions must not stay on the screen while the board is changing.
                        _prompt = null;
                        ShowState();
                        foreach (var gameEvent in update.Events)
                        {
                            if (gameEvent is GameStarted && _introShown) continue;
                            if (gameEvent is GameStarted started)
                            {
                                _introShown = true;
                                await PlayIntroAsync(started.StartingSeat, cancellation);
                            }
                            else await PlayEventAsync(gameEvent, cancellation);
                        }
                        // The view is the truth. After correct events this changes nothing on the board.
                        stage.ShowState(update.View);
                        Apply(update.View, update.Prompt, received.At + update.TurnTimeLeftMs);
                        break;

                    case MatchEnded ended:
                        _ended = true;
                        _prompt = null;
                        HideWarning();
                        hud.ShowOnline(true);
                        await PlayEndingAsync(ended, cancellation);
                        hud.ShowResult(ended.Places, ended.Reason);
                        return;
                }
                cancellation.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException)
        {
            // A new snapshot has started its own playback, or the screen is closing.
        }
        finally
        {
            if (!cancellation.IsCancellationRequested)
            {
                _isPlaying = false;
                stage.SetSpeed(1);
                ShowState();
                _ = MakeOnlyMoveAsync(cancellation);
            }
        }
    }

    /// <summary>Shows on the board who has won. The player may skip it.</summary>
    private async Task PlayEndingAsync(MatchEnded ended, CancellationToken cancellation)
    {
        if (_view is null || MatchEnding.Of(_view, ended.Places, ended.Reason) is not { } ending) return;
        using var skip = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        _ending = skip;
        try
        {
            if (ending.IsTimeUp)
            {
                hud.ShowTimeUp();
                await stage.WaitAsync(MatchTuning.TimeUpSeconds, skip.Token);
            }
            hud.ShowEnding(ending);
            await stage.PlayEndingAsync(ending.Seat, ending.Look != ResultLook.Defeat, skip.Token);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            // Skipped.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The result must come in any case.
            Godot.GD.PushError($"Could not show the end of the match: {exception}");
        }
        finally
        {
            _ending = null;
        }
    }

    /// <summary>Goes from the scene at the end of the match straight to the result.</summary>
    public void SkipEnding() => _ending?.Cancel();

    private float PlaybackSpeed => _queue.Count > 0 && !_isIntroPlaying ? MatchTuning.CatchUpSpeed : 1;

    /// <summary>Always at the normal speed: the first turn arrives during it in every match, and the server gives extra time for it.</summary>
    private async Task PlayIntroAsync(int startingSeat, CancellationToken cancellation)
    {
        _isIntroPlaying = true;
        stage.SetSpeed(PlaybackSpeed);
        await hud.ShowIntroAsync(startingSeat, cancellation);
        _isIntroPlaying = false;
        stage.SetSpeed(PlaybackSpeed);
    }

    /// <summary>Moves for a player who has nothing to choose and turned this on in the settings. A tap in the meantime is faster and wins.</summary>
    private async Task MakeOnlyMoveAsync(CancellationToken cancellation)
    {
        // It must not confirm the presence of a player who was warned.
        if (!movesAlone() || !CanAct || _warned || TurnInput.OnlyMoveOf(_prompt!.LegalActions) is not { } move) return;
        var decision = _prompt.ActionNumber;
        try
        {
            await stage.WaitAsync(MatchTuning.OnlyMoveSeconds, cancellation);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (CanAct && !_warned && _prompt!.ActionNumber == decision) await SubmitAsync(move);
    }

    private async Task PlayEventAsync(GameEvent gameEvent, CancellationToken cancellation)
    {
        try
        {
            _player ??= new EventPlayer(stage, hud, AbilityOf);
            await _player.PlayAsync(gameEvent, _viewerSeat, cancellation);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A broken animation must not stop the match. The state after the update is still shown.
            Godot.GD.PushError($"Could not play {gameEvent}: {exception}");
        }
    }

    /// <summary>
    /// GameStarted is usually already included in the first snapshot, so a new match is recognized by its state.
    /// </summary>
    private bool IsNewMatch(GameView view) => !_introShown && view is { TurnNumber: <= 1, Phase: TurnPhase.BeforeRoll }
        && view.Seats.SelectMany(s => s.Pawns).All(p => p.Location.Zone == PawnZone.StartBase);

    /// <summary><c>null</c> while the catalog is not loaded.</summary>
    private AbilityId? AbilityOf(PawnRef pawn)
    {
        var type = _view?.Seats.SelectMany(s => s.Pawns).First(p => p.Pawn == pawn).Type;
        return _catalog?.Pawns.FirstOrDefault(p => p.Id == type)?.Ability.Id;
    }

    private void Apply(GameView view, ActionPrompt? prompt, long turnEndsAt)
    {
        (_view, _prompt, _turnEndsAt) = (view, prompt, turnEndsAt);
        ShowState();
    }

    private void ShowState()
    {
        if (_view is not null) hud.ShowState(_view, CanAct ? _prompt!.LegalActions : [], _turnEndsAt);
    }

    private void OnWarning(InactivityWarning warning)
    {
        _warned = true;
        hud.ShowInactivityWarning(now() + warning.TimeLeftMs);
    }

    private void HideWarning()
    {
        _warned = false;
        hud.ShowInactivityWarning(null);
    }

    private void OnControlChanged(SeatControlChanged changed)
    {
        if (changed.Seat == _viewerSeat) HideWarning();
        hud.ShowController(changed.Seat, changed.Controller, changed.ReturnTimeLeftMs);
    }

    private void OnConnection(ConnectionState state)
    {
        if (_ended) return;
        if (state != ConnectionState.Connected)
        {
            // Network has given up, e.g. because the server no longer accepts this version of the game. Asking again tells why.
            var gaveUp = _wasOffline && state == ConnectionState.Disconnected;
            _wasOffline = true;
            hud.ShowOnline(false);
            if (gaveUp) _ = EnterAsync();
            return;
        }

        hud.ShowOnline(true);
        if (!_wasOffline) return;
        _wasOffline = false;
        // Network joins again by itself. No snapshot comes when the match ended in the meantime.
        _ = _match is null ? EnterAsync() : CheckStillActiveAsync();
    }

    /// <summary>Also when the time to return has passed, because the server sends nothing to a player who is out of the match.</summary>
    public async Task CheckStillActiveAsync()
    {
        if (_ended) return;
        var active = await client.GetActiveMatchAsync(_closing.Token);
        if (_closing.IsCancellationRequested || _ended || active.Value is not { } value) return;
        if (value.Match != _match) GoToMenu();
    }

    /// <summary>The server tells nothing more about this match. The menu shows the penalty, if there is one.</summary>
    private void GoToMenu()
    {
        // The result may already be waiting behind the last animations.
        if (_queue.Any(r => r.Message is MatchEnded)) return;
        _ended = true;
        _playback.Cancel();
        _queue.Clear();
        leave();
    }
}
