using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;

namespace Runepawn.Server.Matchmaking;

/// <summary>The <c>matchmaking</c> schema: which matches a player left. Nothing outside this module reads it.</summary>
internal sealed class LeaveHistory(IConfiguration configuration, LeavePenalty penalty) : IHostedService, IAsyncDisposable
{
    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(
        configuration.GetConnectionString("Runepawn") ?? throw new InvalidOperationException("The connection string Runepawn is missing."));

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
        await using var command = _source.CreateCommand("""
            BEGIN;
            SELECT pg_advisory_xact_lock(hashtext('runepawn.matchmaking'));
            CREATE SCHEMA IF NOT EXISTS matchmaking;
            CREATE TABLE IF NOT EXISTS matchmaking.leaves (
                player_id uuid NOT NULL,
                match_id uuid NOT NULL,
                left_at timestamptz NOT NULL,
                PRIMARY KEY (player_id, match_id));
            COMMIT;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Remembers a leave and forgets the player's old ones. Repeating it changes nothing.</summary>
    public async Task AddAsync(PlayerId player, MatchId match, DateTimeOffset leftAt, CancellationToken cancellationToken)
    {
        await using var batch = _source.CreateBatch();
        batch.BatchCommands.Add(new("DELETE FROM matchmaking.leaves WHERE player_id = $1 AND left_at < $2")
        {
            Parameters = { new() { Value = player.Value }, new() { Value = leftAt - penalty.Memory } },
        });
        batch.BatchCommands.Add(new("INSERT INTO matchmaking.leaves VALUES ($1, $2, $3) ON CONFLICT DO NOTHING")
        {
            Parameters = { new() { Value = player.Value }, new() { Value = match.Value }, new() { Value = leftAt } },
        });
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<DateTimeOffset>> FindAsync(PlayerId player, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("SELECT left_at FROM matchmaking.leaves WHERE player_id = $1");
        command.Parameters.Add(new() { Value = player.Value });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var leaves = new List<DateTimeOffset>();
        while (await reader.ReadAsync(cancellationToken)) leaves.Add(reader.GetFieldValue<DateTimeOffset>(0));
        return leaves;
    }

    public ValueTask DisposeAsync() => _source.DisposeAsync();
}
