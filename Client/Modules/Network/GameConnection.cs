using System.Net;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Network;

/// <summary>
/// The SignalR connection for matchmaking, rooms and the match. It opens after the login, so that the player learns about
/// a lost connection also in the menu, and stays open until the session ends. When it breaks, it is opened again and the player returns to the match.
/// </summary>
/// <remarks>
/// SignalR's own automatic reconnection is not used: it gives no control over the token
/// and does not cover the first connection, and returning to a match needs both.
/// </remarks>
internal sealed class GameConnection : IMatchmakingClient, IRoomClient, IMatchClient, IAsyncDisposable
{
    private enum Search
    {
        None,
        /// <summary>JoinQueue was sent and its caller will learn about a failure from the result.</summary>
        Requested,
        /// <summary>Only a message can tell the player about a failure.</summary>
        Active,
    }

    private readonly SessionClient _session;
    private readonly IClientEventBus _events;
    private readonly NetworkOptions _options;

    private readonly SemaphoreSlim _connecting = new(1, 1);
    private readonly SemaphoreSlim _queueCalls = new(1, 1);

    /// <summary>
    /// Guards the fields below. Events are published under it to keep their order. That is safe, because this class
    /// runs on the thread pool, where the bus only stores an event for the main thread.
    /// </summary>
    private readonly Lock _lock = new();
    private HubConnection? _hub;
    private ConnectionState _state = ConnectionState.Disconnected;
    /// <summary>Cancelled when the session ends. Work started before that must not touch the next session.</summary>
    private CancellationTokenSource _sessionLifetime = new();
    private bool _recovering;
    /// <summary>The match to return to after a disconnection.</summary>
    private MatchId? _match;
    private Search _search;
    /// <summary>A search was cut off, so the server may still have the player in the queue or already in a match.</summary>
    private bool _searchCutOff;
    private MatchId? _announcedMatch;

    public GameConnection(SessionClient session, IClientEventBus events, NetworkOptions options)
    {
        (_session, _events, _options) = (session, events, options);
        session.Started += Open;
        session.Ended += Close;
    }

    // Cancelling works until the call is sent. After that the server acts on it anyway, so the result must be awaited.

    public Task<Result> JoinQueueAsync(GameMode mode, int bots = 0, CancellationToken cancellationToken = default) =>
        QueueCallAsync(async () =>
        {
            var connected = await ConnectAsync(cancellationToken);
            if (!connected.IsSuccess) return connected;
            cancellationToken.ThrowIfCancellationRequested();

            lock (_lock) _search = Search.Requested;
            var result = await InvokeAsync(GameHub.JoinQueue, new JoinQueueRequest(mode, bots));
            lock (_lock)
            {
                // A message that came before the reply may have changed the state already.
                if (result.Error?.Code == ErrorCode.AlreadyInQueue) _search = Search.Active;
                else if (_search == Search.Requested) _search = result.IsSuccess ? Search.Active : Search.None;
            }
            return result;
        }, cancellationToken);

    public Task<Result> LeaveQueueAsync(CancellationToken cancellationToken = default) =>
        QueueCallAsync(async () =>
        {
            var result = await InvokeAsync(GameHub.LeaveQueue, new LeaveQueueRequest());
            if (result.IsSuccess)
                lock (_lock) _search = Search.None;
            return result;
        }, cancellationToken);

    public Task<Result> StartNowAsync(CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.StartNow, new StartNowRequest()), cancellationToken);

    public Task<Result> CreateRoomAsync(CancellationToken cancellationToken = default) =>
        EnterRoomAsync(GameHub.CreateRoom, new CreateRoomRequest(), cancellationToken);

    public Task<Result> JoinRoomAsync(string code, CancellationToken cancellationToken = default) =>
        EnterRoomAsync(GameHub.JoinRoom, new JoinRoomRequest(code), cancellationToken);

    public Task<Result> LeaveRoomAsync(CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.LeaveRoom, new LeaveRoomRequest()), cancellationToken);

    public Task<Result> SetReadyAsync(bool ready, CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.SetReady, new SetReadyRequest(ready)), cancellationToken);

    public Task<Result> SetBotsAsync(int bots, CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.SetRoomBots, new SetRoomBotsRequest(bots)), cancellationToken);

    public Task<Result> RemovePlayerAsync(PlayerId player, CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.RemoveFromRoom, new RemoveFromRoomRequest(player)), cancellationToken);

    public Task<Result> StartRoomAsync(CancellationToken cancellationToken = default) =>
        QueueCallAsync(() => InvokeAsync(GameHub.StartRoom, new StartRoomRequest()), cancellationToken);

    public Task<Result<LeavePenaltyResponse>> GetLeavePenaltyAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => _session.SendAsync<LeavePenaltyResponse>(HttpMethod.Get, ApiRoutes.LeavePenalty, null, cancellationToken),
            cancellationToken);

    public Task<Result<ActiveMatchResponse>> GetActiveMatchAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => _session.SendAsync<ActiveMatchResponse>(HttpMethod.Get, ApiRoutes.ActiveMatch, null, cancellationToken),
            cancellationToken);

    /// <summary>After <see cref="ErrorCode.NoConnection"/> it keeps trying in the background.</summary>
    public Task<Result> JoinMatchAsync(MatchId match, CancellationToken cancellationToken = default) =>
        Task.Run(async () =>
        {
            CancellationToken session;
            lock (_lock) session = _sessionLifetime.Token;

            var result = await ConnectAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            lock (_lock)
            {
                if (session.IsCancellationRequested) return Result.Fail(ErrorCode.Unauthorized);
                if (result.IsSuccess || IsNoConnection(result)) _match = match;
                if (IsNoConnection(result)) Recover();
            }
            if (!result.IsSuccess) return result;

            result = await InvokeAsync(GameHub.JoinMatch, new JoinMatchRequest(match));
            if (!result.IsSuccess && !IsNoConnection(result)) Forget(match);
            return result;
        }, cancellationToken);

    public Task<Result> SubmitActionAsync(
        MatchId match, long actionNumber, GameAction action, CancellationToken cancellationToken = default) =>
        Task.Run(() => InvokeAsync(GameHub.SubmitAction, new SubmitActionRequest(match, actionNumber, action)), cancellationToken);

    public Task<Result> ConfirmPresenceAsync(MatchId match, CancellationToken cancellationToken = default) =>
        Task.Run(() => InvokeAsync(GameHub.ConfirmPresence, new ConfirmPresenceRequest(match)), cancellationToken);

    public Task<Result> LeaveMatchAsync(MatchId match, CancellationToken cancellationToken = default) =>
        Task.Run(async () =>
        {
            var result = await InvokeAsync(GameHub.LeaveMatch, new LeaveMatchRequest(match));
            // Otherwise the next reconnection would try to return to the match.
            if (result.Error?.Code is null or ErrorCode.MatchAlreadyEnded or ErrorCode.MatchNotFound) Forget(match);
            return result;
        }, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        _session.Started -= Open;
        _session.Ended -= Close;
        HubConnection? hub;
        lock (_lock) hub = Reset();
        if (hub is not null) await DisposeQuietlyAsync(hub);
    }

    private Task<Result> EnterRoomAsync(string method, Message request, CancellationToken cancellationToken) =>
        QueueCallAsync(async () =>
        {
            var connected = await ConnectAsync(cancellationToken);
            return connected.IsSuccess ? await InvokeAsync(method, request) : connected;
        }, cancellationToken);

    /// <summary>
    /// Calls about the queue and the room wait for each other, so a quick cancel cannot overtake the search it cancels. The place in the line is
    /// taken before the thread pool gets the work, because the pool may start a later call first.
    /// </summary>
    private Task<Result> QueueCallAsync(Func<Task<Result>> call, CancellationToken cancellationToken)
    {
        var turn = _queueCalls.WaitAsync(cancellationToken);
        return Task.Run(async () =>
        {
            await turn;
            try
            {
                return await call();
            }
            finally
            {
                _queueCalls.Release();
            }
        });
    }

    /// <summary>Opens the connection unless it is open, and returns to the match if there is one.</summary>
    private async Task<Result> ConnectAsync(CancellationToken cancellationToken)
    {
        await _connecting.WaitAsync(cancellationToken);
        try
        {
            CancellationToken session;
            lock (_lock)
            {
                if (_state == ConnectionState.Connected) return Result.Ok;
                session = _sessionLifetime.Token;
                SetState(_recovering ? ConnectionState.Reconnecting : ConnectionState.Connecting);
            }

            var started = await _session.WithTokenAsync(token => StartAsync(token, session), r => r.Error, cancellationToken);
            var result = started.Value ?? new Result(started.Error);
            if (result.IsSuccess) result = await RestoreAsync();

            HubConnection? failed = null;
            lock (_lock)
            {
                if (session.IsCancellationRequested) return Result.Fail(ErrorCode.Unauthorized);
                // The connection may have broken again in the meantime.
                if (result.IsSuccess && _hub is null) result = Result.Fail(ErrorCode.NoConnection);
                if (result.IsSuccess)
                {
                    SetState(ConnectionState.Connected);
                }
                else
                {
                    (failed, _hub) = (_hub, null);
                    SetState(_recovering ? ConnectionState.Reconnecting : ConnectionState.Disconnected);
                }
            }
            if (failed is not null) _ = DisposeQuietlyAsync(failed);
            return result;
        }
        catch (OperationCanceledException)
        {
            lock (_lock)
                if (_state == ConnectionState.Connecting) SetState(ConnectionState.Disconnected);
            throw;
        }
        finally
        {
            _connecting.Release();
        }
    }

    private async Task<Result> StartAsync(string accessToken, CancellationToken session)
    {
        var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_options.ServerUrl, GameHub.Route),
                options => options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken))
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions))
            .WithServerTimeout(_options.ServerTimeout)
            .WithKeepAliveInterval(_options.PingInterval)
            .Build();
        hub.On<ServerEnvelope>(GameHub.Receive, envelope => Receive(hub, envelope.Message));
        hub.Closed += _ =>
        {
            Lose(hub);
            return Task.CompletedTask;
        };

        lock (_lock)
        {
            if (session.IsCancellationRequested) return Result.Fail(ErrorCode.Unauthorized);
            // Set before the start, because messages can arrive as soon as it is done.
            _hub = hub;
        }

        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(session);
            limit.CancelAfter(_options.CallTimeout);
            await hub.StartAsync(limit.Token);
            return Result.Ok;
        }
        catch (Exception exception)
        {
            lock (_lock)
                if (_hub == hub) _hub = null;
            _ = DisposeQuietlyAsync(hub);
            var code = exception is HttpRequestException { StatusCode: { } status }
                ? status switch
                {
                    HttpStatusCode.Unauthorized => ErrorCode.Unauthorized,
                    _ => ErrorCode.ServerUnavailable,
                }
                : ErrorCode.NoConnection;
            return Result.Fail(code, exception.Message);
        }
    }

    /// <summary>Brings the server and the client back in step after a break. Fails only when the connection broke again.</summary>
    private async Task<Result> RestoreAsync()
    {
        bool searchCutOff;
        lock (_lock) searchCutOff = _searchCutOff;
        if (searchCutOff)
        {
            // The server may not have noticed the break yet, and would pair a player who was told the search had failed.
            var left = await InvokeAsync(GameHub.LeaveQueue, new LeaveQueueRequest());
            if (IsNoConnection(left)) return left;
            var active = await _session.SendAsync<ActiveMatchResponse>(
                HttpMethod.Get, ApiRoutes.ActiveMatch, null, CancellationToken.None);
            if (active.Error is { Code: ErrorCode.NoConnection } error) return new Result(error);

            lock (_lock)
            {
                _searchCutOff = false;
                // MatchReady was sent to the broken connection.
                if (active.Value?.Match is { } missed) Announce(new MatchReady(missed));
            }
        }

        MatchId? match;
        lock (_lock) match = _match;
        if (match is not { } current) return Result.Ok;

        var joined = await InvokeAsync(GameHub.JoinMatch, new JoinMatchRequest(current));
        if (IsNoConnection(joined)) return joined;
        // The match ended in the meantime. MatchView finds out through GetActiveMatch once it sees Connected.
        if (!joined.IsSuccess) Forget(current);
        return Result.Ok;
    }

    private async Task<Result> InvokeAsync(string method, Message request)
    {
        HubConnection? hub;
        lock (_lock) hub = _hub;
        if (hub is not { State: HubConnectionState.Connected }) return Result.Fail(ErrorCode.NoConnection);

        try
        {
            using var limit = new CancellationTokenSource(_options.CallTimeout);
            var reply = await hub.InvokeAsync<HubReply?>(method, request, limit.Token);
            return reply is null ? Result.Fail(ErrorCode.Unknown, "Empty reply.") : new Result(reply.Error);
        }
        catch (HubException exception)
        {
            return Result.Fail(ErrorCode.Unknown, exception.Message);
        }
        catch (Exception exception)
        {
            // No reply in time is the first sign of a dead network. Waiting for a missing ping would take longer.
            Lose(hub);
            _ = DisposeQuietlyAsync(hub);
            return Result.Fail(ErrorCode.NoConnection, exception.Message);
        }
    }

    private void Receive(HubConnection hub, ServerMessage message)
    {
        lock (_lock)
        {
            if (_hub != hub) return;
            switch (message)
            {
                case SearchStarted:
                    _search = Search.Active;
                    break;
                case SearchCancelled or SearchFailed:
                    _search = Search.None;
                    break;
                case MatchReady ready:
                    _search = Search.None;
                    Announce(ready);
                    return;
                case MatchEnded ended when ended.Match == _match:
                    _match = null;
                    break;
            }
            _events.Publish(message);
        }
    }

    /// <summary>Call under the lock. After a cut off search the same match can be reported twice.</summary>
    private void Announce(MatchReady ready)
    {
        if (_announcedMatch == ready.Match) return;
        _announcedMatch = ready.Match;
        _events.Publish(ready);
    }

    private void Forget(MatchId match)
    {
        lock (_lock)
            if (_match == match) _match = null;
    }

    private void Lose(HubConnection hub)
    {
        lock (_lock)
        {
            if (_hub != hub) return;
            _hub = null;
            if (_search != Search.None) _searchCutOff = true;
            var tellPlayer = _search == Search.Active;
            _search = Search.None;

            Recover();
            if (tellPlayer) _events.Publish(new SearchFailed(new Error(ErrorCode.NoConnection)));
        }
    }

    /// <summary>Call under the lock.</summary>
    private void Recover()
    {
        SetState(ConnectionState.Reconnecting);
        if (_recovering) return;
        _recovering = true;
        var session = _sessionLifetime.Token;
        _ = Task.Run(() => RecoverAsync(session));
    }

    private async Task RecoverAsync(CancellationToken session)
    {
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                var delay = _options.ReconnectDelays[Math.Min(attempt, _options.ReconnectDelays.Count - 1)];
                // Spread out, so that all players do not return in the same moment after a server restart.
                await Task.Delay(delay * (0.8 + 0.4 * Random.Shared.NextDouble()), session);

                var result = await ConnectAsync(session);
                lock (_lock)
                {
                    if (session.IsCancellationRequested) return;
                    if (_state == ConnectionState.Connected)
                    {
                        _recovering = false;
                        return;
                    }
                    if (result.Error?.Code is ErrorCode.Unauthorized or ErrorCode.UnsupportedVersion)
                    {
                        // Trying again cannot help.
                        _recovering = false;
                        SetState(ConnectionState.Disconnected);
                        return;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The session ended.
        }
    }

    private void Open()
    {
        CancellationToken session;
        lock (_lock) session = _sessionLifetime.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                var result = await ConnectAsync(session);
                lock (_lock)
                    if (!session.IsCancellationRequested && result.Error?.Code is (ErrorCode.NoConnection or ErrorCode.ServerUnavailable)) Recover();
            }
            catch (OperationCanceledException)
            {
                // The session ended.
            }
        }, session);
    }

    private void Close()
    {
        HubConnection? hub;
        lock (_lock) hub = Reset();
        if (hub is not null) _ = DisposeQuietlyAsync(hub);
    }

    /// <summary>Call under the lock. Returns the connection to dispose.</summary>
    private HubConnection? Reset()
    {
        // CancelAsync, because Cancel would run the cancelled work right here, under the lock.
        _ = _sessionLifetime.CancelAsync();
        _sessionLifetime = new CancellationTokenSource();
        var hub = _hub;
        (_hub, _match, _search, _searchCutOff, _announcedMatch, _recovering) = (null, null, Search.None, false, null, false);
        SetState(ConnectionState.Disconnected);
        return hub;
    }

    /// <summary>Call under the lock.</summary>
    private void SetState(ConnectionState state)
    {
        if (_state == state) return;
        _state = state;
        _events.Publish(new ConnectionStateChanged(state));
    }

    private static bool IsNoConnection(Result result) => result.Error?.Code == ErrorCode.NoConnection;

    private static async Task DisposeQuietlyAsync(HubConnection hub)
    {
        try
        {
            await hub.DisposeAsync();
        }
        catch (Exception)
        {
            // Nothing depends on a connection that is being thrown away.
        }
    }
}
