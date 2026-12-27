using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Loadout;

/// <summary>What the database holds for one player. It may name items that are no longer in the catalog.</summary>
/// <param name="Loadouts">In the order of their numbers.</param>
/// <param name="Active">Number of the loadout that plays in a match, from 1.</param>
internal sealed record PlayerRecord(
    IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders, IReadOnlyList<PlayerLoadout> Loadouts, int Active)
{
    public PlayerLoadout Loadout => Loadouts[Active - 1];
}

/// <summary>The <c>loadout</c> schema. Nothing outside this module reads it.</summary>
internal sealed class LoadoutDatabase(IConfiguration configuration, Catalog catalog) : IHostedService, IAsyncDisposable
{
    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(
        configuration.GetConnectionString("Runepawn") ?? throw new InvalidOperationException("The connection string Runepawn is missing."));

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
        await using var command = _source.CreateCommand($"""
            BEGIN;
            SELECT pg_advisory_xact_lock(hashtext('runepawn.loadout'));
            CREATE SCHEMA IF NOT EXISTS loadout;
            CREATE TABLE IF NOT EXISTS loadout.owned_pawns (
                player_id uuid NOT NULL,
                pawn text NOT NULL,
                PRIMARY KEY (player_id, pawn));
            CREATE TABLE IF NOT EXISTS loadout.owned_commanders (
                player_id uuid NOT NULL,
                commander text NOT NULL,
                PRIMARY KEY (player_id, commander));
            CREATE TABLE IF NOT EXISTS loadout.loadouts (
                player_id uuid NOT NULL,
                pawns text[] NOT NULL,
                commander text,
                number int NOT NULL,
                active boolean NOT NULL,
                PRIMARY KEY (player_id, number));
            -- Up to version 0.5.1 a player had one loadout. It stays the active one, and the others start as its copies.
            DO $$ BEGIN
                IF NOT EXISTS (
                    SELECT FROM information_schema.columns
                    WHERE table_schema = 'loadout' AND table_name = 'loadouts' AND column_name = 'number')
                THEN
                    ALTER TABLE loadout.loadouts
                        ADD COLUMN number int NOT NULL DEFAULT 1,
                        ADD COLUMN active boolean NOT NULL DEFAULT true,
                        DROP CONSTRAINT loadouts_pkey,
                        ADD PRIMARY KEY (player_id, number);
                    INSERT INTO loadout.loadouts (player_id, pawns, commander, number, active)
                        SELECT player_id, pawns, commander, copy, false
                        FROM loadout.loadouts, generate_series(2, {PlayerLoadout.SavedCount}) AS copy;
                END IF;
            END $$;
            -- Up to version 0.6.0 only complete loadouts were saved.
            ALTER TABLE loadout.loadouts ALTER COLUMN commander DROP NOT NULL;
            COMMIT;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);

        // Content added to the starter set since the last start also goes to players who already have a loadout.
        // The casts keep each array one parameter instead of the whole list of them.
        await using var batch = _source.CreateBatch();
        batch.BatchCommands.Add(Command(
            "INSERT INTO loadout.owned_pawns SELECT player_id, unnest($1) FROM loadout.loadouts WHERE active ON CONFLICT DO NOTHING",
            (object)Ids(catalog.Starter.Pawns)));
        batch.BatchCommands.Add(Command(
            "INSERT INTO loadout.owned_commanders SELECT player_id, unnest($1) FROM loadout.loadouts WHERE active ON CONFLICT DO NOTHING",
            (object)catalog.Starter.Commanders.Select(c => c.Value).ToArray()));
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task<PlayerRecord?> FindAsync(PlayerId player, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            SELECT
                ARRAY(SELECT pawn FROM loadout.owned_pawns WHERE player_id = $1),
                ARRAY(SELECT commander FROM loadout.owned_commanders WHERE player_id = $1),
                pawns,
                commander,
                number,
                active
            FROM loadout.loadouts WHERE player_id = $1 ORDER BY number
            """);
        command.Parameters.Add(new() { Value = player.Value });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        var pawns = Pawns(reader.GetFieldValue<string[]>(0));
        CommanderId[] commanders = [.. reader.GetFieldValue<string[]>(1).Select(c => new CommanderId(c))];
        var loadouts = new List<PlayerLoadout>();
        var active = 1;
        do
        {
            loadouts.Add(new PlayerLoadout(Pawns(reader.GetFieldValue<string[]>(2)), reader.IsDBNull(3) ? null : new CommanderId(reader.GetString(3))));
            if (reader.GetBoolean(5)) active = reader.GetInt32(4);
        }
        while (await reader.ReadAsync(cancellationToken));
        return new PlayerRecord(pawns, commanders, loadouts, active);

        static PawnTypeId[] Pawns(string[] ids) => [.. ids.Select(p => new PawnTypeId(p))];
    }

    /// <summary>Adds the starter content. Repeating it changes nothing, also when the player has saved another loadout since.</summary>
    public async Task GrantAsync(PlayerId player, StarterContent starter, CancellationToken cancellationToken)
    {
        // A batch runs in one transaction, so a player never has only a part of the content.
        await using var batch = _source.CreateBatch();
        AddItems(batch, player, starter.Pawns, starter.Commanders);
        batch.BatchCommands.Add(Command(
            "INSERT INTO loadout.loadouts (player_id, pawns, commander, number, active) "
            + "SELECT $1, $2, $3, number, number = 1 FROM generate_series(1, $4) AS number ON CONFLICT DO NOTHING",
            player.Value, Ids(starter.Loadout.Pawns), (object?)starter.Loadout.Commander?.Value ?? DBNull.Value, PlayerLoadout.SavedCount));
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Adds the items that the player does not own yet.</summary>
    public async Task AddAsync(
        PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken)
    {
        await using var batch = _source.CreateBatch();
        AddItems(batch, player, pawns, commanders);
        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Replaces one loadout and makes it the active one.</summary>
    public async Task SaveAsync(PlayerId player, int number, PlayerLoadout loadout, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            UPDATE loadout.loadouts SET
                pawns = CASE WHEN number = $4 THEN $2 ELSE pawns END,
                commander = CASE WHEN number = $4 THEN $3 ELSE commander END,
                active = number = $4
            WHERE player_id = $1
            """);
        command.Parameters.Add(new() { Value = player.Value });
        command.Parameters.Add(new() { Value = Ids(loadout.Pawns) });
        command.Parameters.Add(new() { Value = (object?)loadout.Commander?.Value ?? DBNull.Value });
        command.Parameters.Add(new() { Value = number });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => _source.DisposeAsync();

    private static void AddItems(
        NpgsqlBatch batch, PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders)
    {
        batch.BatchCommands.Add(Command(
            "INSERT INTO loadout.owned_pawns SELECT $1, unnest($2) ON CONFLICT DO NOTHING", player.Value, Ids(pawns)));
        batch.BatchCommands.Add(Command(
            "INSERT INTO loadout.owned_commanders SELECT $1, unnest($2) ON CONFLICT DO NOTHING",
            player.Value, commanders.Select(c => c.Value).ToArray()));
    }

    private static string[] Ids(IEnumerable<PawnTypeId> pawns) => [.. pawns.Select(p => p.Value)];

    private static NpgsqlBatchCommand Command(string sql, params object[] values)
    {
        var command = new NpgsqlBatchCommand(sql);
        foreach (var value in values) command.Parameters.Add(new() { Value = value });
        return command;
    }
}
