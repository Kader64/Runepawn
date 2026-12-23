using Runepawn.Client.Menu;
using Runepawn.Client.Tests.Menu;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Xunit;

namespace Runepawn.Client.Tests.MenuLogic;

public sealed class MatchSearchTests : IDisposable
{
    private readonly FakeBus _events = new();
    private readonly ManualTime _time = new();
    private readonly FakeServer _server;
    private readonly MatchSearch _search;

    public MatchSearchTests()
    {
        _server = new FakeServer(_events);
        _search = new MatchSearch(_server, _events, _time);
    }

    public void Dispose() => _search.Dispose();

    [Fact]
    public async Task Time_runs_from_the_server_confirmation()
    {
        var reply = new TaskCompletionSource();
        _server.HoldJoin = reply.Task;
        var start = _search.StartAsync(GameMode.Duel1v1);
        _time.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(SearchState.Joining, _search.State);
        Assert.Equal(TimeSpan.Zero, _search.Elapsed);

        reply.SetResult();
        await start;
        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal(SearchState.Searching, _search.State);
        Assert.False(_search.IsSlow);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(_search.IsSlow);
        Assert.Equal(SearchState.Searching, _search.State);
    }

    [Fact]
    public async Task Second_search_starts_from_zero()
    {
        await _search.StartAsync(GameMode.Duel1v1);
        _time.Advance(TimeSpan.FromSeconds(90));
        await _search.CancelAsync();
        await _search.StartAsync(GameMode.Duel1v1);

        Assert.Equal(TimeSpan.Zero, _search.Elapsed);
    }

    [Theory]
    [InlineData(ErrorCode.NoConnection)]
    [InlineData(ErrorCode.ServerUnavailable)]
    [InlineData(ErrorCode.LoadoutIncomplete)]
    public async Task Refused_search_reports_the_reason(ErrorCode code)
    {
        _server.JoinError = code;
        await _search.StartAsync(GameMode.Duel1v1);

        Assert.Equal(SearchState.Idle, _search.State);
        Assert.Equal(code, _search.Error?.Code);
    }

    [Fact]
    public async Task Player_already_in_a_match_goes_to_it()
    {
        _server.JoinError = ErrorCode.AlreadyInMatch;
        await _search.StartAsync(GameMode.Duel1v1);

        Assert.Equal(SearchState.Found, _search.State);
    }

    [Fact]
    public async Task Play_pressed_twice_joins_once()
    {
        await _search.StartAsync(GameMode.Duel1v1);
        await _search.StartAsync(GameMode.Duel1v1);

        Assert.Equal(1, _server.Joins);
    }

    [Fact]
    public async Task Late_cancellation_message_does_not_stop_a_new_search()
    {
        await _search.StartAsync(GameMode.Duel1v1);
        _events.Publish(new SearchCancelled());

        Assert.Equal(SearchState.Searching, _search.State);
    }

    [Fact]
    public async Task Reply_after_cancelling_does_not_reopen_the_search()
    {
        var reply = new TaskCompletionSource();
        _server.HoldJoin = reply.Task;
        var start = _search.StartAsync(GameMode.Duel1v1);
        await _search.CancelAsync();
        reply.SetResult();
        await start;

        Assert.Equal(SearchState.Idle, _search.State);
        Assert.Null(_search.Error);
    }

    [Theory]
    [InlineData(ErrorCode.NotInQueue)]
    [InlineData(ErrorCode.NoConnection)]
    public async Task Cancelling_ends_the_search_when_the_queue_is_already_left(ErrorCode code)
    {
        await _search.StartAsync(GameMode.Duel1v1);
        _server.LeaveError = code;
        await _search.CancelAsync();

        Assert.Equal(SearchState.Idle, _search.State);
        Assert.Null(_search.Error);
    }

    [Fact]
    public async Task Refused_cancellation_keeps_searching()
    {
        await _search.StartAsync(GameMode.Duel1v1);
        _server.LeaveError = ErrorCode.ServerUnavailable;
        await _search.CancelAsync();

        Assert.Equal(SearchState.Searching, _search.State);
        Assert.Equal(ErrorCode.ServerUnavailable, _search.Error?.Code);
    }

    [Fact]
    public void Match_found_just_before_cancelling_is_still_entered()
    {
        _events.Publish(new MatchReady(MatchId.New()));

        Assert.Equal(SearchState.Found, _search.State);
    }

    [Fact]
    public async Task Lost_connection_stops_the_search_with_a_reason()
    {
        await _search.StartAsync(GameMode.Duel1v1);
        _events.Publish(new SearchFailed(new Error(ErrorCode.NoConnection)));

        Assert.Equal(SearchState.Idle, _search.State);
        Assert.Equal(ErrorCode.NoConnection, _search.Error?.Code);
    }

    private sealed class FakeBus : IClientEventBus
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
}
