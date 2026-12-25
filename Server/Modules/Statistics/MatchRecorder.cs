using Runepawn.Contracts.Server;

namespace Runepawn.Server.Statistics;

/// <summary>Saves finished matches. The two events of a match can come in any order.</summary>
internal sealed class MatchRecorder(StatisticsDatabase database) : IServerEventHandler<MatchCompleted>, IServerEventHandler<MatchPaid>
{
    public Task HandleAsync(MatchCompleted serverEvent, CancellationToken cancellationToken) =>
        database.SaveAsync(PlayerMatch.From(serverEvent), cancellationToken);

    public Task HandleAsync(MatchPaid serverEvent, CancellationToken cancellationToken) =>
        database.SavePointsAsync(serverEvent.Match, serverEvent.Player, serverEvent.Points, cancellationToken);
}
