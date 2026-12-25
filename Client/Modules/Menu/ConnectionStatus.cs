using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

/// <summary>Remembers whether the connection is being restored, for a screen that opens only after it broke.</summary>
internal sealed class ConnectionStatus : IDisposable
{
    private readonly IDisposable _subscription;

    public ConnectionStatus(IClientEventBus events) => _subscription = events.Subscribe<ConnectionStateChanged>(e =>
    {
        IsReconnecting = e.State == ConnectionState.Reconnecting;
        Changed?.Invoke();
    });

    public event Action? Changed;

    public bool IsReconnecting { get; private set; }

    public void Dispose() => _subscription.Dispose();
}
