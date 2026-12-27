using System.Collections.Concurrent;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>
/// Delivers events in the order they were published. On the main thread <see cref="Publish"/> delivers at once,
/// except inside a handler: then the event waits until the current one has reached all its handlers.
/// Events from other threads wait for <see cref="Pump"/>, which App calls every frame.
/// </summary>
internal sealed class ClientEventBus(Action<Exception> onHandlerError) : IClientEventBus
{
    private readonly int _mainThread = Environment.CurrentManagedThreadId;
    private readonly ConcurrentQueue<IClientEvent> _queue = new();
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, Subscription[]> _subscriptions = [];
    private bool _delivering;

    public void Publish(IClientEvent clientEvent)
    {
        ArgumentNullException.ThrowIfNull(clientEvent);
        _queue.Enqueue(clientEvent);
        if (Environment.CurrentManagedThreadId == _mainThread) Pump();
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        var subscription = new Subscription(this, typeof(TEvent), e => handler((TEvent)e));
        lock (_lock)
            _subscriptions[typeof(TEvent)] = [.. _subscriptions.GetValueOrDefault(typeof(TEvent), []), subscription];
        return subscription;
    }

    /// <summary>Main thread only.</summary>
    public void Pump()
    {
        if (_delivering) return;
        _delivering = true;
        try
        {
            while (_queue.TryDequeue(out var clientEvent)) Deliver(clientEvent);
        }
        finally
        {
            _delivering = false;
        }
    }

    private void Deliver(IClientEvent clientEvent)
    {
        Subscription[] subscriptions;
        lock (_lock) subscriptions = _subscriptions.GetValueOrDefault(clientEvent.GetType(), []);

        foreach (var subscription in subscriptions)
        {
            if (subscription.IsDisposed) continue;
            try
            {
                subscription.Handler(clientEvent);
            }
            catch (Exception exception)
            {
                // A broken module must not stop the event from reaching the others.
                onHandlerError(exception);
            }
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (_lock)
            _subscriptions[subscription.EventType] =
                [.. _subscriptions[subscription.EventType].Where(s => s != subscription)];
    }

    private sealed class Subscription(ClientEventBus bus, Type eventType, Action<IClientEvent> handler) : IDisposable
    {
        private volatile bool _disposed;

        public Type EventType { get; } = eventType;
        public Action<IClientEvent> Handler { get; } = handler;
        public bool IsDisposed => _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            bus.Remove(this);
        }
    }
}
