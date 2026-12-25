using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Server.Statistics;

/// <summary>The <c>statistics</c> schema. Nothing outside this module reads it.</summary>
internal sealed class StatisticsDatabase(IConfiguration configuration) : IHostedService, IAsyncDisposable
{
    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(
        configuration.GetConnectionString("Runepawn") ?? throw new InvalidOperationException("The connection string Runepawn is missing."));

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
        await using var command = _source.CreateCommand("""
            BEGIN;
            SELECT pg_advisory_xact_lock(hashtext('runepawn.statistics'));
            CREATE SCHEMA IF NOT EXISTS statistics;
            CREATE TABLE IF NOT EXISTS statistics.matches (
                player_id uuid NOT NULL,
                match_id uuid NOT NULL,
                mode text NOT NULL,
                bots integer NOT NULL,
                place integer,
                started_at timestamptz NOT NULL,
                ended_at timestamptz NOT NULL,
                rounds integer,
                commander text,
                pawns text[],
                captured integer NOT NULL,
                lost integer NOT NULL,
                home integer NOT NULL,
                PRIMARY KEY (player_id, match_id));
            CREATE TABLE IF NOT EXISTS statistics.points (
                player_id uuid NOT NULL,
                match_id uuid NOT NULL,
                points integer NOT NULL,
                PRIMARY KEY (player_id, match_id));
            -- Has a row when the matches from before this module are here.
            CREATE TABLE IF NOT EXISTS statistics.old_matches (taken_over_at timestamptz NOT NULL);
            COMMIT;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Replaces what is already there, so a repeated event changes nothing.</summary>
    public async Task SaveAsync(IReadOnlyList<PlayerMatch> matches, CancellationToken cancellationToken)
    {
        if (matches.Count == 0) return;
        await using var batch = _source.CreateBatch();
        foreach (var match in matches) batch.BatchCommands.Add(Insert(match, """
            DO UPDATE SET (mode, bots, place, started_at, ended_at, rounds, commander, pawns, captured, lost, home) =
                (excluded.mode, excluded.bots, excluded.place, excluded.started_at, excluded.ended_at, excluded.rounds,
                 excluded.commander, excluded.pawns, excluded.captured, excluded.lost, excluded.home)
            """));
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SavePointsAsync(MatchId match, PlayerId player, int points, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("INSERT INTO statistics.points VALUES ($1, $2, $3) ON CONFLICT DO NOTHING");
        command.Parameters.Add(new() { Value = player.Value });
        command.Parameters.Add(new() { Value = match.Value });
        command.Parameters.Add(new() { Value = points });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> HasOldMatchesAsync(CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("SELECT EXISTS (SELECT FROM statistics.old_matches)");
        return (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    /// <summary>All of them or none. A match that has just come with its event stays, because it has more data.</summary>
    public async Task SaveOldMatchesAsync(IReadOnlyList<PlayerMatch> matches, CancellationToken cancellationToken)
    {
        await using var connection = await _source.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var batch = new NpgsqlBatch(connection, transaction);
        foreach (var match in matches) batch.BatchCommands.Add(Insert(match, "DO NOTHING"));
        batch.BatchCommands.Add(new NpgsqlBatchCommand("INSERT INTO statistics.old_matches VALUES (now())"));
        await batch.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <returns>The newest first.</returns>
    public async Task<IReadOnlyList<PlayerMatch>> FindMatchesAsync(PlayerId player, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            SELECT match_id, mode, bots, place, started_at, ended_at, rounds, commander, pawns, captured, lost, home, points
            FROM statistics.matches LEFT JOIN statistics.points USING (player_id, match_id)
            WHERE player_id = $1 ORDER BY ended_at DESC
            """);
        command.Parameters.Add(new() { Value = player.Value });
        var matches = new List<PlayerMatch>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            matches.Add(new PlayerMatch(
                player, new MatchId(reader.GetGuid(0)), Enum.Parse<GameMode>(reader.GetString(1)), reader.GetInt32(2), Number(3),
                reader.GetFieldValue<DateTimeOffset>(4), reader.GetFieldValue<DateTimeOffset>(5), Number(6),
                reader.IsDBNull(7) ? null : new CommanderId(reader.GetString(7)),
                reader.IsDBNull(8) ? null : [.. reader.GetFieldValue<string[]>(8).Select(pawn => new PawnTypeId(pawn))],
                reader.GetInt32(9), reader.GetInt32(10), reader.GetInt32(11), Number(12)));
        }
        return matches;

        int? Number(int column) => reader.IsDBNull(column) ? null : reader.GetInt32(column);
    }

    public ValueTask DisposeAsync() => _source.DisposeAsync();

    private static NpgsqlBatchCommand Insert(PlayerMatch match, string onConflict)
    {
        var command = new NpgsqlBatchCommand($"""
            INSERT INTO statistics.matches VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13)
            ON CONFLICT (player_id, match_id) {onConflict}
            """);
        object?[] values =
        [
            match.Player.Value, match.Match.Value, match.Mode.ToString(), match.Bots, match.Place, match.StartedAt, match.EndedAt,
            match.Rounds, match.Commander?.Value, match.Pawns?.Select(pawn => pawn.Value).ToArray(), match.Captured, match.Lost, match.Home,
        ];
        foreach (var value in values) command.Parameters.Add(new() { Value = value ?? DBNull.Value });
        return command;
    }
}
