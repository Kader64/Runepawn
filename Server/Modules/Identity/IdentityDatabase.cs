using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Runepawn.Server.Identity;

/// <summary>
/// The module's own connection pool. It is wrapped, because a bare <see cref="NpgsqlDataSource"/> in the container
/// would collide with those of other modules.
/// </summary>
internal sealed class IdentityDatabase(IConfiguration configuration) : IAsyncDisposable
{
    private const string ConnectionStringName = "Runepawn";

    public NpgsqlDataSource Source { get; } = NpgsqlDataSource.Create(
        configuration.GetConnectionString(ConnectionStringName)
        ?? throw new InvalidOperationException($"The connection string {ConnectionStringName} is missing."));

    public ValueTask DisposeAsync() => Source.DisposeAsync();
}

/// <summary>Creates the tables before the server accepts requests.</summary>
internal sealed class SchemaSetup(IdentityDatabase database) : IHostedService
{
    // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
    private const string Schema = """
        BEGIN;
        SELECT pg_advisory_xact_lock(hashtext('runepawn.identity'));
        CREATE SCHEMA IF NOT EXISTS identity;

        CREATE TABLE IF NOT EXISTS identity.players (
            id uuid PRIMARY KEY,
            display_name text NOT NULL,
            created_at timestamptz NOT NULL,
            -- False until all handlers of PlayerRegistered have finished.
            registration_announced boolean NOT NULL DEFAULT false
        );

        -- Null until the player changes the name for the first time.
        ALTER TABLE identity.players ADD COLUMN IF NOT EXISTS name_changed_at timestamptz;

        CREATE INDEX IF NOT EXISTS players_created_at ON identity.players (created_at);

        -- Separate from players, so that Google and email can later become further ways to log in to the same account.
        CREATE TABLE IF NOT EXISTS identity.guest_devices (
            device_id uuid PRIMARY KEY,
            player_id uuid NOT NULL REFERENCES identity.players (id),
            secret_hash bytea NOT NULL
        );

        -- One row per login. A refresh replaces the hash, so only the newest refresh token matches.
        CREATE TABLE IF NOT EXISTS identity.sessions (
            id uuid PRIMARY KEY,
            player_id uuid NOT NULL REFERENCES identity.players (id),
            token_hash bytea NOT NULL,
            expires_at timestamptz NOT NULL
        );
        CREATE INDEX IF NOT EXISTS sessions_player_id ON identity.sessions (player_id);
        COMMIT;
        """;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand(Schema);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
