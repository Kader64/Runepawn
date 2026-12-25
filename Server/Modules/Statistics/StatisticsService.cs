using Runepawn.Contracts.Common;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Server.Statistics;

internal sealed class StatisticsService(StatisticsDatabase database) : IStatisticsService
{
    public async Task<Result<StatisticsResponse>> GetStatisticsAsync(PlayerId player, CancellationToken cancellationToken) =>
        Result<StatisticsResponse>.Ok(Calculation.Calculate(await database.FindMatchesAsync(player, cancellationToken)));
}
