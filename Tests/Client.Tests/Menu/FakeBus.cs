using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.MenuLogic;

/// <summary>Hands every event over at once.</summary>
internal sealed class FakeBus : IClientEventBus
{
    private readonly List<(Type Type, Action<IClientEvent> Handler)> _handlers = [];

    public void Publish(IClientEvent clientEvent)
    {
        foreach (var (_, handler) in _handlers.Where(h => h.Type == clientEvent.GetType()).ToList()) handler(clientEvent);
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IClientEvent
    {
        var entry = (typeof(TEvent), (Action<IClientEvent>)(e => handler((TEvent)e)));
        _handlers.Add(entry);
        return new Unsubscribe(() => _handlers.Remove(entry));
    }

    private sealed class Unsubscribe(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
