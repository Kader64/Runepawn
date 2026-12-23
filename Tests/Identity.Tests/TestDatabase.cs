using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Runepawn.Server.Identity.Tests;

/// <summary>An empty PostgreSQL database shared by the tests of one class.</summary>
public sealed class TestDatabase : IAsyncLifetime
{
    private readonly string _name = $"identity_test_{Guid.NewGuid():N}";
    private PostgreSqlContainer? _container;
    private string _server = "";

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable("RUNEPAWN_TEST_POSTGRES") is { Length: > 0 } server)
        {
            _server = server;
        }
        else
        {
            _container = new PostgreSqlBuilder("postgres:18").Build();
            await _container.StartAsync();
            _server = _container.GetConnectionString();
        }

        await ExecuteAsync(_server, $"CREATE DATABASE {_name}");
        ConnectionString = new NpgsqlConnectionStringBuilder(_server) { Database = _name }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
        else await ExecuteAsync(_server, $"DROP DATABASE {_name} WITH (FORCE)");
    }

    /// <summary>All rows of a table as text, to check what is really stored.</summary>
    public async Task<string> DumpAsync(string table)
    {
        await using var source = NpgsqlDataSource.Create(ConnectionString);
        await using var command = source.CreateCommand($"SELECT coalesce(string_agg(t::text, E'\\n'), '') FROM {table} t");
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
