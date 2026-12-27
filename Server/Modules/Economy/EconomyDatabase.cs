using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;

namespace Runepawn.Server.Economy;

/// <summary>Items that a player bought.</summary>
internal sealed record Items(IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<CommanderId> Commanders)
{
    public int Count => Pawns.Count + Commanders.Count;
}

/// <summary>The <c>economy</c> schema. Nothing outside this module reads it.</summary>
internal sealed class EconomyDatabase(IConfiguration configuration, EconomyBalance balance) : IHostedService, IAsyncDisposable
{
    public const string PawnKind = "pawn";
    public const string CommanderKind = "commander";

    private readonly NpgsqlDataSource _source = NpgsqlDataSource.Create(
        configuration.GetConnectionString("Runepawn") ?? throw new InvalidOperationException("The connection string Runepawn is missing."));

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The lock covers servers starting together: IF NOT EXISTS alone can still fail in a race.
        await using var command = _source.CreateCommand("""
            BEGIN;
            SELECT pg_advisory_xact_lock(hashtext('runepawn.economy'));
            CREATE SCHEMA IF NOT EXISTS economy;
            CREATE TABLE IF NOT EXISTS economy.accounts (
                player_id uuid PRIMARY KEY,
                crowns integer NOT NULL CHECK (crowns >= 0),
                runes integer NOT NULL CHECK (runes >= 0),
                level integer NOT NULL DEFAULT 1,
                points integer NOT NULL DEFAULT 0,
                day date NOT NULL DEFAULT '2000-01-01',
                today text[],
                has_taken_gift boolean NOT NULL DEFAULT false,
                has_won_today boolean NOT NULL DEFAULT false,
                bot_matches_today integer NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS economy.purchases (
                player_id uuid NOT NULL,
                kind text NOT NULL,
                item text NOT NULL,
                bought_in text NOT NULL,
                bought_at timestamptz NOT NULL,
                is_delivered boolean NOT NULL DEFAULT false,
                PRIMARY KEY (player_id, kind, item));
            CREATE TABLE IF NOT EXISTS economy.payments (
                payment_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                player_id uuid NOT NULL,
                currency text NOT NULL,
                amount integer NOT NULL,
                items text[] NOT NULL,
                paid_at timestamptz NOT NULL);
            CREATE TABLE IF NOT EXISTS economy.complete_sets (
                player_id uuid NOT NULL,
                set_id text NOT NULL,
                PRIMARY KEY (player_id, set_id));
            CREATE TABLE IF NOT EXISTS economy.match_rewards (
                match_id uuid NOT NULL,
                player_id uuid NOT NULL,
                crowns integer NOT NULL,
                runes integer NOT NULL,
                points integer NOT NULL,
                PRIMARY KEY (match_id, player_id));
            COMMIT;
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Bought items that the player has not received yet.</summary>
    public async Task<Items> FindUndeliveredAsync(PlayerId player, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand(
            "SELECT kind, item FROM economy.purchases WHERE player_id = $1 AND NOT is_delivered");
        command.Parameters.Add(new() { Value = player.Value });
        var (pawns, commanders) = (new List<PawnTypeId>(), new List<CommanderId>());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (reader.GetString(0) == PawnKind) pawns.Add(new PawnTypeId(reader.GetString(1)));
            else commanders.Add(new CommanderId(reader.GetString(1)));
        }
        return new Items(pawns, commanders);
    }

    public async Task MarkDeliveredAsync(PlayerId player, Items items, CancellationToken cancellationToken)
    {
        await using var command = _source.CreateCommand("""
            UPDATE economy.purchases SET is_delivered = true
            WHERE player_id = $1 AND ((kind = 'pawn' AND item = ANY ($2)) OR (kind = 'commander' AND item = ANY ($3)))
            """);
        command.Parameters.Add(new() { Value = player.Value });
        command.Parameters.Add(new() { Value = items.Pawns.Select(pawn => pawn.Value).ToArray() });
        command.Parameters.Add(new() { Value = items.Commanders.Select(commander => commander.Value).ToArray() });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Opens the account of a player, a new one if needed. Until the change is disposed, others wait for it.</summary>
    public async Task<AccountChange> OpenAsync(PlayerId player, CancellationToken cancellationToken)
    {
        var connection = await _source.OpenConnectionAsync(cancellationToken);
        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken);
            var change = new AccountChange(connection, transaction, player);
            await change.LoadAsync(balance.NewPlayer, cancellationToken);
            return change;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => _source.DisposeAsync();
}

/// <summary>A change of one account in a transaction. Without <see cref="CommitAsync"/> nothing of it stays.</summary>
internal sealed class AccountChange(NpgsqlConnection connection, NpgsqlTransaction transaction, PlayerId player) : IAsyncDisposable
{
    public Account Account { get; private set; } = null!;

    public async Task LoadAsync(Wallet newPlayer, CancellationToken cancellationToken)
    {
        await ExecuteAsync("INSERT INTO economy.accounts (player_id, crowns, runes) VALUES ($1, $2, $3) ON CONFLICT DO NOTHING",
            cancellationToken, player.Value, newPlayer.Crowns, newPlayer.Runes);
        await using var command = Command("""
            SELECT crowns, runes, level, points, day, today, has_taken_gift, has_won_today, bot_matches_today
            FROM economy.accounts WHERE player_id = $1 FOR UPDATE
            """, player.Value);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        Account = new Account
        {
            Crowns = reader.GetInt32(0),
            Runes = reader.GetInt32(1),
            Level = reader.GetInt32(2),
            Points = reader.GetInt32(3),
            Day = reader.GetFieldValue<DateOnly>(4),
            Today = reader.IsDBNull(5) ? null : [.. reader.GetFieldValue<string[]>(5).Select(pawn => new PawnTypeId(pawn))],
            HasTakenGift = reader.GetBoolean(6),
            HasWonToday = reader.GetBoolean(7),
            BotMatchesToday = reader.GetInt32(8),
        };
    }

    /// <returns><c>false</c> when the player has already bought one of the items. Then the change must not be committed.</returns>
    public async Task<bool> TryAddPurchaseAsync(
        Items items, Currency currency, int amount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        string[] kinds = [.. items.Pawns.Select(_ => EconomyDatabase.PawnKind), .. items.Commanders.Select(_ => EconomyDatabase.CommanderKind)];
        string[] ids = [.. items.Pawns.Select(pawn => pawn.Value), .. items.Commanders.Select(commander => commander.Value)];
        var added = await ExecuteAsync("""
            INSERT INTO economy.purchases (player_id, kind, item, bought_in, bought_at)
            SELECT $1, kind, item, $4, $5 FROM unnest($2, $3) AS bought (kind, item) ON CONFLICT DO NOTHING
            """, cancellationToken, player.Value, kinds, ids, currency.ToString(), now);
        if (added != items.Count) return false;
        await ExecuteAsync("INSERT INTO economy.payments (player_id, currency, amount, items, paid_at) VALUES ($1, $2, $3, $4, $5)",
            cancellationToken, player.Value, currency.ToString(), amount, ids, now);
        return true;
    }

    /// <returns><c>false</c> when the set was already rewarded.</returns>
    public async Task<bool> TryAddCompleteSetAsync(PawnSetId set, CancellationToken cancellationToken) =>
        await ExecuteAsync("INSERT INTO economy.complete_sets VALUES ($1, $2) ON CONFLICT DO NOTHING",
            cancellationToken, player.Value, set.Value) == 1;

    /// <returns><c>false</c> when the match was already rewarded. Then the change must not be committed.</returns>
    public async Task<bool> TryAddMatchAsync(MatchId match, IReadOnlyList<Reward> rewards, int points, CancellationToken cancellationToken) =>
        await ExecuteAsync("INSERT INTO economy.match_rewards VALUES ($1, $2, $3, $4, $5) ON CONFLICT DO NOTHING",
            cancellationToken, match.Value, player.Value, rewards.Sum(reward => reward.Crowns), rewards.Sum(reward => reward.Runes), points) == 1;

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await ExecuteAsync("""
            UPDATE economy.accounts SET crowns = $2, runes = $3, level = $4, points = $5, day = $6, today = $7,
                has_taken_gift = $8, has_won_today = $9, bot_matches_today = $10
            WHERE player_id = $1
            """, cancellationToken,
            player.Value, Account.Crowns, Account.Runes, Account.Level, Account.Points, Account.Day,
            (object?)Account.Today?.Select(pawn => pawn.Value).ToArray() ?? DBNull.Value,
            Account.HasTakenGift, Account.HasWonToday, Account.BotMatchesToday);
        await transaction.CommitAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await transaction.DisposeAsync();
        await connection.DisposeAsync();
    }

    private async Task<int> ExecuteAsync(string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = Command(sql, values);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private NpgsqlCommand Command(string sql, params object[] values)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var value in values) command.Parameters.Add(new() { Value = value });
        return command;
    }
}
