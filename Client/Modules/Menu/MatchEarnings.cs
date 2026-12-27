using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Menu;

/// <summary>Keeps the rewards of the last match, which arrive while the match is still on the screen, until the menu shows them.</summary>
internal sealed class MatchEarnings : IDisposable
{
    private readonly IDisposable _subscription;
    private MatchRewarded? _waiting;

    public MatchEarnings(IClientEventBus events) => _subscription = events.Subscribe<MatchRewarded>(rewarded =>
    {
        _waiting = rewarded;
        Arrived?.Invoke();
    });

    /// <summary>The player may be back in the menu before the server has counted the rewards.</summary>
    public event Action? Arrived;

    /// <summary>Each match is returned only once.</summary>
    public MatchRewarded? Take()
    {
        var rewarded = _waiting;
        _waiting = null;
        return rewarded;
    }

    public void Dispose() => _subscription.Dispose();
}
