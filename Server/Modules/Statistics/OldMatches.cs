using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Statistics;

/// <summary>
/// Takes over the matches played before this module existed, once. It waits until all modules have started, because the archive
/// belongs to another one.
/// </summary>
internal sealed class OldMatches(StatisticsDatabase database, IMatchArchive archive, ILogger<OldMatches> logger) : IHostedLifecycleService
{
    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (await database.HasOldMatchesAsync(cancellationToken)) return;
            var matches = new List<PlayerMatch>();
            await foreach (var match in archive.GetMatchesAsync(cancellationToken)) matches.AddRange(PlayerMatch.From(match));
            await database.SaveOldMatchesAsync(matches, cancellationToken);
            logger.LogInformation("Took over {Count} results of players from old matches.", matches.Count);
        }
        catch (Exception exception)
        {
            // The game works without them, and the next start tries again.
            logger.LogError(exception, "The old matches were not taken over.");
        }
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
