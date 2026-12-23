using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;

namespace Runepawn.Server.GameSession;

/// <param name="Players">In seat order.</param>
/// <param name="Places">From the first to the last, <c>null</c> for a bot. Empty when the match was aborted.</param>
internal sealed record MatchResult(
    MatchId Match, IReadOnlyList<PlayerId> Players, IReadOnlyList<PlayerId?> Places, MatchEndReason Reason,
    DateTimeOffset StartedAt, DateTimeOffset EndedAt);

/// <summary>The <c>game_session</c> schema. Nothing outside this module reads it.</summary>
internal sealed class MatchResults(IConfiguration configuration) : IHostedService, IAsyncDisposable
{
    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(
        configuration.GetConnectionString("Runepawn") ?? throw new InvalidOperationException("The connection string Runepawn is missing."));

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
        await using var command = _source.CreateCommand("""
            BEGIN;
            SELECT pg_advisory_xact_lock(hashtext('runepawn.game_session'));
            CREATE SCHEMA IF NOT EXISTS game_session;
            CREATE TABLE IF NOT EXISTS game_session.matches (
                match_id uuid PRIMARY KEY,
                players uuid[] NOT NULL,
                winner uuid,
                reason text NOT NULL,
                started_at timestamptz NOT NULL,
                ended_at timestamptz NOT NULL);
            ALTER TABLE game_session.matches ADD COLUMN IF NOT EXISTS places uuid[];
            COMMIT;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task SaveAsync(MatchResult result, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            INSERT INTO game_session.matches (match_id, players, winner, reason, started_at, ended_at, places)
            VALUES ($1, $2, $3, $4, $5, $6, $7)
            """);
        command.Parameters.Add(new() { Value = result.Match.Value });
        command.Parameters.Add(new() { Value = result.Players.Select(player => player.Value).ToArray() });
        command.Parameters.Add(new() { Value = result.Places.FirstOrDefault() is { } winner ? winner.Value : DBNull.Value });
        command.Parameters.Add(new() { Value = result.Reason.ToString() });
        command.Parameters.Add(new() { Value = result.StartedAt });
        command.Parameters.Add(new() { Value = result.EndedAt });
        command.Parameters.Add(new() { Value = result.Places.Select(player => player?.Value).ToArray() });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <returns>Players of a finished match, or <c>null</c> when it is not known.</returns>
    public async Task<IReadOnlyList<PlayerId>?> FindPlayersAsync(MatchId match, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("SELECT players FROM game_session.matches WHERE match_id = $1");
        command.Parameters.Add(new() { Value = match.Value });
        return await command.ExecuteScalarAsync(cancellationToken) is Guid[] players
            ? [.. players.Select(player => new PlayerId(player))]
            : null;
    }

    public ValueTask DisposeAsync() => _source.DisposeAsync();
}
