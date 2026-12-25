using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;

namespace Runepawn.Client.Network;

/// <summary>
/// Logs in and keeps the tokens. Tokens are refreshed when the server rejects them, not by their expiry time,
/// because the clock of a phone can be wrong.
/// </summary>
internal sealed class SessionClient : ISessionClient, IDisposable
{
    private readonly RestClient _rest;
    private readonly AccountStore _store;
    private readonly IClientEventBus _events;
    private readonly NetworkOptions _options;

    /// <summary>One login, refresh or logout at a time. A refresh token works only once, so two refreshes must not race.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile PlayerSummary? _player;
    private AuthResponse? _auth;

    public SessionClient(RestClient rest, AccountStore store, IClientEventBus events, NetworkOptions options)
    {
        (_rest, _store, _events, _options) = (rest, store, events, options);
        try
        {
            _player = store.Load()?.Player;
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            // The player only has to choose the guest login again.
        }
    }

    /// <summary>Raised after a login by the player or at the start of the game. Handlers must not wait for this class.</summary>
    public event Action? Started;

    /// <summary>Raised after a logout or when the session expired. Handlers must not wait for this class.</summary>
    public event Action? Ended;

    /// <summary>Remembered between launches. The first request then logs in by itself.</summary>
    public PlayerSummary? CurrentPlayer => _player;

    // The public methods move to the thread pool, so that nothing here blocks a frame.
    public Task<Result<PlayerSummary>> LoginAsGuestAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => LockedAsync(async () =>
        {
            var login = await LoginAsync(cancellationToken);
            if (login.IsSuccess) Started?.Invoke();
            return login.IsSuccess ? Result<PlayerSummary>.Ok(_player!) : Result<PlayerSummary>.Fail(login.Error.Code, login.Error.Detail);
        }, cancellationToken), cancellationToken);

    /// <summary>Always ends the session on this device. The server is told if it can be reached.</summary>
    public Task<Result> LogoutAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => LockedAsync(async () =>
        {
            var auth = _auth;
            var forgotten = End();
            if (auth is not null)
                await _rest.SendAndForgetAsync(
                    ApiRoutes.Logout, new LogoutRequest(auth.RefreshToken), auth.AccessToken, _options.LogoutTimeout);
            return forgotten;
        }, cancellationToken), cancellationToken);

    /// <summary>Remembers the name that the server has accepted, and publishes <see cref="NameChanged"/>.</summary>
    public Task RenameAsync(string name) =>
        Task.Run(() => LockedAsync(() =>
        {
            if (_player is not { } player) return Task.FromResult(false);
            _player = player with { DisplayName = name };
            try
            {
                if (_store.Load() is { } account) _store.Save(account with { Player = _player });
            }
            catch (Exception exception) when (IsFileFailure(exception))
            {
                // The next login brings the name again.
            }
            _events.Publish(new NameChanged(name));
            return Task.FromResult(true);
        }, CancellationToken.None));

    /// <summary>
    /// Sends a request that needs a token. When the server rejects the token, gets a new one and tries once more.
    /// </summary>
    public async Task<Result<T>> SendAsync<T>(
        HttpMethod method, string route, Message? body, CancellationToken cancellationToken) where T : class
    {
        var result = await WithTokenAsync(async token => await _rest.SendAsync<T>(method, route, body, token, cancellationToken),
            r => r.Error, cancellationToken);
        return result.Value ?? Result<T>.Fail(result.Error!.Code, result.Error.Detail);
    }

    /// <summary>Runs <paramref name="call"/> with a token, and once more with a new one after <see cref="ErrorCode.Unauthorized"/>.</summary>
    /// <returns>The last result of the call, or an error when there was no token to call with.</returns>
    public async Task<Result<T>> WithTokenAsync<T>(
        Func<string, Task<T>> call, Func<T, Error?> errorOf, CancellationToken cancellationToken) where T : class
    {
        var token = await GetAccessTokenAsync(rejected: null, cancellationToken);
        if (!token.IsSuccess) return Result<T>.Fail(token.Error.Code, token.Error.Detail);

        var result = await call(token.Value);
        if (errorOf(result)?.Code != ErrorCode.Unauthorized) return Result<T>.Ok(result);

        token = await GetAccessTokenAsync(rejected: token.Value, cancellationToken);
        if (!token.IsSuccess) return Result<T>.Fail(token.Error.Code, token.Error.Detail);
        return Result<T>.Ok(await call(token.Value));
    }

    public void Dispose() => _gate.Dispose();

    /// <param name="rejected">The token the server has just refused, if any.</param>
    private Task<Result<string>> GetAccessTokenAsync(string? rejected, CancellationToken cancellationToken) =>
        LockedAsync(async () =>
        {
            if (_player is null) return Result<string>.Fail(ErrorCode.Unauthorized, "Nobody is logged in.");
            // Another request may have refreshed the token while this one waited.
            if (_auth is { } current && current.AccessToken != rejected) return Result<string>.Ok(current.AccessToken);

            var renewed = await RenewAsync();
            if (renewed.IsSuccess) return Result<string>.Ok(renewed.Value.AccessToken);
            if (!IsRejection(renewed.Error)) return Result<string>.Fail(renewed.Error.Code, renewed.Error.Detail);

            End();
            _events.Publish(new SessionExpired());
            return Result<string>.Fail(ErrorCode.Unauthorized, renewed.Error.Detail);
        }, cancellationToken);

    /// <summary>
    /// Refreshes the token. When the server refuses, logs in with the device secret: the reply to the previous refresh
    /// may have been lost with the network, and the old refresh token no longer works then.
    /// Not cancellable, because giving up halfway would lose the new refresh token the same way.
    /// </summary>
    private async Task<Result<AuthResponse>> RenewAsync()
    {
        if (_auth is { } auth)
        {
            var refreshed = await _rest.SendAsync<AuthResponse>(
                HttpMethod.Post, ApiRoutes.Refresh, new RefreshTokenRequest(auth.RefreshToken), null, CancellationToken.None);
            if (refreshed.IsSuccess) return Accept(refreshed.Value);
            if (!IsRejection(refreshed.Error)) return refreshed;
        }
        return await LoginAsync(CancellationToken.None);
    }

    private async Task<Result<AuthResponse>> LoginAsync(CancellationToken cancellationToken)
    {
        try
        {
            var account = _store.LoadOrCreate();
            var login = await _rest.SendAsync<AuthResponse>(HttpMethod.Post, ApiRoutes.GuestLogin,
                new GuestLoginRequest(account.DeviceId, account.DeviceSecret), null, cancellationToken);
            if (!login.IsSuccess) return login;

            var player = new PlayerSummary(login.Value.Player, login.Value.DisplayName);
            if (account.Player != player) _store.Save(account with { Player = player });
            return Accept(login.Value);
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            return Result<AuthResponse>.Fail(ErrorCode.Unknown, exception.Message);
        }
    }

    private Result<AuthResponse> Accept(AuthResponse auth)
    {
        _auth = auth;
        _player = new PlayerSummary(auth.Player, auth.DisplayName);
        return Result<AuthResponse>.Ok(auth);
    }

    private Result End()
    {
        _auth = null;
        _player = null;
        Ended?.Invoke();
        try
        {
            if (_store.Load() is { Player: not null } account) _store.Save(account with { Player = null });
            return Result.Ok;
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            return Result.Fail(ErrorCode.Unknown, exception.Message);
        }
    }

    private async Task<T> LockedAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await action();
        }
        finally
        {
            _gate.Release();
        }
    }

    private static bool IsRejection(Error error) =>
        error.Code is ErrorCode.Unauthorized or ErrorCode.InvalidRefreshToken or ErrorCode.InvalidDeviceCredentials;

    private static bool IsFileFailure(Exception exception) => exception is System.IO.IOException or UnauthorizedAccessException;
}
