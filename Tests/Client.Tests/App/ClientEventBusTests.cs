using Runepawn.Client.App;
using Runepawn.Contracts.Client;
using Xunit;

namespace Runepawn.Client.Tests.App;

public sealed class ClientEventBusTests
{
    private sealed record First(int Number) : IClientEvent;
    private sealed record Second : IClientEvent;

    private readonly List<Exception> _errors = [];
    private readonly ClientEventBus _bus;

    public ClientEventBusTests() => _bus = new ClientEventBus(_errors.Add);

    [Fact]
    public void Delivers_by_runtime_type()
    {
        var log = new List<int>();
        _bus.Subscribe<First>(e => log.Add(e.Number));
        _bus.Subscribe<Second>(_ => log.Add(-1));

        IClientEvent clientEvent = new First(7);
        _bus.Publish(clientEvent);

        Assert.Equal([7], log);
    }

    [Fact]
    public void Event_published_in_a_handler_waits_for_the_current_one()
    {
        var log = new List<string>();
        _bus.Subscribe<First>(_ => { _bus.Publish(new Second()); log.Add("first a"); });
        _bus.Subscribe<First>(_ => log.Add("first b"));
        _bus.Subscribe<Second>(_ => log.Add("second"));

        _bus.Publish(new First(1));

        Assert.Equal(["first a", "first b", "second"], log);
    }

    [Fact]
    public void Event_from_another_thread_is_delivered_by_Pump_in_order()
    {
        var log = new List<(int Number, int Thread)>();
        _bus.Subscribe<First>(e => log.Add((e.Number, Environment.CurrentManagedThreadId)));

        var thread = new Thread(() => { for (var i = 0; i < 100; i++) _bus.Publish(new First(i)); });
        thread.Start();
        thread.Join();

        Assert.Empty(log);
        _bus.Pump();
        Assert.Equal(Enumerable.Range(0, 100).Select(i => (i, Environment.CurrentManagedThreadId)), log);
    }

    [Fact]
    public void Disposed_subscription_gets_nothing_even_during_delivery()
    {
        var count = 0;
        IDisposable? later = null;
        _bus.Subscribe<First>(_ => later!.Dispose());
        later = _bus.Subscribe<First>(_ => count++);

        _bus.Publish(new First(1));
        _bus.Publish(new First(2));

        Assert.Equal(0, count);
    }

    [Fact]
    public void Failing_handler_does_not_stop_the_others()
    {
        var delivered = false;
        _bus.Subscribe<First>(_ => throw new InvalidOperationException("broken"));
        _bus.Subscribe<First>(_ => delivered = true);

        _bus.Publish(new First(1));

        Assert.True(delivered);
        Assert.Equal("broken", Assert.Single(_errors).Message);
    }
}
