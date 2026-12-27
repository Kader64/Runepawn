using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

/// <param name="Players">In seat order.</param>
/// <param name="Places">From the first to the last, <c>null</c> for a bot. Empty when the match was aborted.</param>
internal sealed record MatchResult(
    MatchId Match, IReadOnlyList<PlayerId> Players, IReadOnlyList<PlayerId?> Places, MatchEndReason Reason,
    DateTimeOffset StartedAt, DateTimeOffset EndedAt);

/// <summary>The <c>game_session</c> schema. Nothing outside this module reads it.</summary>
internal sealed class MatchResults(IConfiguration configuration) : IMatchArchive, IHostedService, IAsyncDisposable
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

    public async IAsyncEnumerable<SavedMatch> GetMatchesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            SELECT match_id, players, winner, places, started_at, ended_at FROM game_session.matches
            WHERE reason <> $1 ORDER BY ended_at
            """);
        command.Parameters.Add(new() { Value = nameof(MatchEndReason.Aborted) });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            PlayerId[] players = [.. reader.GetFieldValue<Guid[]>(1).Select(player => new PlayerId(player))];
            PlayerId? winner = reader.IsDBNull(2) ? null : new PlayerId(reader.GetGuid(2));
            // The first versions did not save the places.
            PlayerId?[] places = reader.IsDBNull(3) ? []
                : [.. reader.GetFieldValue<Guid?[]>(3).Select(player => player is { } id ? new PlayerId(id) : (PlayerId?)null)];
            yield return new SavedMatch(
                new MatchId(reader.GetGuid(0)), ModeOf(players.Length), players, winner, places,
                reader.GetFieldValue<DateTimeOffset>(4), reader.GetFieldValue<DateTimeOffset>(5));
        }
    }

    /// <summary>The mode is not saved, but every mode has its own number of players.</summary>
    private static GameMode ModeOf(int players) =>
        players switch { 1 => GameMode.BotMatch, 2 => GameMode.Duel1v1, _ => GameMode.FourPlayers };

    public ValueTask DisposeAsync() => _source.DisposeAsync();
}
