using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>Where to go next, or the error that stopped the player.</summary>
internal sealed record EntryResult(ScreenId Next, Error? Error = null);

/// <summary>The way from launch to the main menu, or back into a match that is still being played.</summary>
internal sealed class GameEntry(ISessionClient session, IMatchClient match)
{
    /// <summary>
    /// Used by the loading screen. Network remembers the last player on the device,
    /// so nobody is logged in only on the first launch and after logging out.
    /// </summary>
    /// <param name="onProgress">Receives the text key of the current step and the part already done (0–1).</param>
    public async Task<EntryResult> ResumeAsync(Action<string, float> onProgress, CancellationToken cancellationToken = default)
    {
        if (session.CurrentPlayer is null)
        {
            onProgress("menu.loading.ready", 1);
            return new EntryResult(ScreenId.Login);
        }

        return await LoginAsync(onProgress, cancellationToken);
    }

    public async Task<EntryResult> LoginAsync(Action<string, float> onProgress, CancellationToken cancellationToken = default)
    {
        onProgress("menu.loading.account", 0.3f);
        var login = await session.LoginAsGuestAsync(cancellationToken);
        if (!login.IsSuccess) return new EntryResult(ScreenId.Login, login.Error);

        onProgress("menu.loading.match", 0.7f);
        var active = await match.GetActiveMatchAsync(cancellationToken);
        if (!active.IsSuccess) return new EntryResult(ScreenId.Login, active.Error);

        onProgress("menu.loading.ready", 1);
        return new EntryResult(active.Value.Match is null ? ScreenId.Home : ScreenId.Match);
    }
}
