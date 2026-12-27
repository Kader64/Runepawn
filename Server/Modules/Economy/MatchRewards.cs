using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Economy;

/// <summary>Pays the players of a finished match and tells them about it.</summary>
internal sealed class MatchRewards(
    EconomyDatabase database, EconomyBalance balance, IPlayerNotifier notifier, IServerEventBus events, TimeProvider clock, ILogger<MatchRewards> logger)
    : IServerEventHandler<MatchCompleted>
{
    public async Task HandleAsync(MatchCompleted serverEvent, CancellationToken cancellationToken)
    {
        if (serverEvent.Reason == MatchEndReason.Aborted) return;

        foreach (var player in serverEvent.Players.Except(serverEvent.Forfeited))
        {
            try
            {
                if (await PayAsync(serverEvent, player, cancellationToken) is not { } rewarded) continue;
                await notifier.SendAsync(player, rewarded, cancellationToken);
                await events.PublishAsync(new MatchPaid(serverEvent.Match, player, rewarded.Points), cancellationToken);
            }
            catch (Exception exception)
            {
                // The others must still get theirs.
                logger.LogError(exception, "Match {Match}: {Player} was not rewarded.", serverEvent.Match, player);
            }
        }
    }

    /// <returns><c>null</c> when this match was already paid for.</returns>
    private async Task<MatchRewarded?> PayAsync(MatchCompleted match, PlayerId player, CancellationToken cancellationToken)
    {
        await using var change = await database.OpenAsync(player, cancellationToken);
        var account = change.Account;
        account.StartDay(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        var (rewards, points) = account.AddMatch(
            balance, match.Places.ToList().IndexOf(player), match.Places.Count, againstPlayers: match.Players.Count > 1 && match.Mode != GameMode.Friends);
        if (!await change.TryAddMatchAsync(match.Match, rewards, points, cancellationToken)) return null;

        await change.CommitAsync(cancellationToken);
        return new MatchRewarded(match.Match, rewards, points, account.Wallet, account.LevelIn(balance));
    }
}
