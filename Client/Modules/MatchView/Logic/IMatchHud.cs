using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Logic;

internal enum MatchProblem
{
    /// <summary>The match could not be loaded. The player may try again.</summary>
    LoadFailed,
    /// <summary>The match ended while the player was offline, so the result is unknown.</summary>
    EndedWhileAway,
}

/// <summary>Everything drawn over the board.</summary>
internal interface IMatchHud
{
    /// <summary>All pawns of the player are home. The places are not final before the end, because players can still leave.</summary>
    void ShowFinished(int seat);
    void ShowSeats(IReadOnlyList<MatchSeat> seats, int viewerSeat);
    void ShowCatalog(CatalogResponse catalog);

    /// <summary>The players, then who starts.</summary>
    Task ShowIntroAsync(int startingSeat, CancellationToken cancellation);

    void ShowActiveSeat(int seat);

    /// <summary>A turn of this round begins.</summary>
    /// <returns><c>true</c> when something new begins with the round and the player should have time to read it.</returns>
    bool ShowRound(int round);

    /// <summary>The die of the player lies over the board and stays there with its value until the move.</summary>
    /// <param name="isSure">The 6 was guaranteed.</param>
    Task RollDiceAsync(int value, bool isSure, CancellationToken cancellation);
    /// <param name="legalActions">Empty when the player has nothing to decide now.</param>
    /// <param name="turnEndsAt">In the time of the session's clock.</param>
    void ShowState(GameView view, IReadOnlyList<LegalAction> legalActions, long turnEndsAt);

    /// <summary>Something has happened. The text disappears by itself.</summary>
    /// <param name="key">Translation key.</param>
    void Announce(string key, params object[] args);
    void ShowError(ErrorCode error);

    /// <param name="endsAt">When the bot takes over, <c>null</c> hides the warning.</param>
    void ShowInactivityWarning(long? endsAt);
    /// <param name="returnTimeLeftMs">As in <see cref="SeatControlChanged"/>.</param>
    void ShowController(int seat, SeatController controller, int? returnTimeLeftMs);
    void ShowOnline(bool online);
    /// <param name="blockedForMs">How long the penalty for leaving still closes the matches against players.</param>
    void ShowProblem(MatchProblem? problem, ErrorCode? error = null, int blockedForMs = 0);
    /// <param name="places">All seats, from the first place to the last. Empty when the match was aborted.</param>
    void ShowResult(IReadOnlyList<int> places, MatchEndReason reason);
}
