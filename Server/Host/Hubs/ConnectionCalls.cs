using Runepawn.Contracts.Common;

namespace Runepawn.Server.Host.Hubs;

/// <summary>Runs the calls of one connection one at a time and refuses new ones once the connection is closed.</summary>
internal sealed class ConnectionCalls
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private bool _closed;

    public async Task<HubReply> RunAsync(Func<Task<Result>> call)
    {
        await _turn.WaitAsync();
        try
        {
            // Nobody receives this reply, because the connection no longer exists.
            return _closed ? new HubReply(new Error(ErrorCode.Unknown)) : new HubReply((await call()).Error);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Waits for the call in progress, then refuses the rest.</summary>
    public async Task CloseAsync()
    {
        await _turn.WaitAsync();
        _closed = true;
        _turn.Release();
    }
}
