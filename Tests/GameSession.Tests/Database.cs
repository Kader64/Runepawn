using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>An empty PostgreSQL database, in Docker or on the server from <c>RUNEPAWN_TEST_POSTGRES</c>.</summary>
public sealed class Database : IAsyncLifetime
{
    private readonly string _name = "game_session_test_" + Guid.NewGuid().ToString("N");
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
        else await ExecuteAsync(_server, $"DROP DATABASE IF EXISTS {_name} WITH (FORCE)");
    }

    public Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connectionString);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
