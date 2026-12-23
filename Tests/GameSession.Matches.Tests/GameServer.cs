using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Runepawn.Server.GameSession.Matches.Tests;

/// <summary>The whole server with all its modules, on a free local port and an empty database.</summary>
public sealed class GameServer : IAsyncLifetime
{
    private readonly string _database = $"match_test_{Guid.NewGuid():N}";
    private PostgreSqlContainer? _container;
    private string _postgres = "";

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable("RUNEPAWN_TEST_POSTGRES") is { Length: > 0 } server)
        {
            _postgres = server;
        }
        else
        {
            _container = new PostgreSqlBuilder("postgres:18").Build();
            await _container.StartAsync();
            _postgres = _container.GetConnectionString();
        }

        await ExecuteAsync($"CREATE DATABASE {_database}");
        ConnectionString = new NpgsqlConnectionStringBuilder(_postgres) { Database = _database }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
        else await ExecuteAsync($"DROP DATABASE {_database} WITH (FORCE)");
    }

    /// <param name="clock">Replaces the real clock.</param>
    public Running Start(TimeProvider? clock = null) => new(ConnectionString, clock);

    private async Task ExecuteAsync(string sql)
    {
        await using var source = NpgsqlDataSource.Create(_postgres);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    public sealed class Running : IAsyncDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;

        public Running(string connectionString, TimeProvider? clock)
        {
            _factory = new Factory(connectionString, clock);
            _factory.UseKestrel(0);
            _factory.StartServer();
            Address = _factory.ClientOptions.BaseAddress;
        }

        public Uri Address { get; }

        public ValueTask DisposeAsync() => _factory.DisposeAsync();
    }

    private sealed class Factory(string connectionString, TimeProvider? clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Runepawn", connectionString);
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            if (clock is not null) builder.ConfigureTestServices(services => services.AddSingleton(clock));
        }
    }
}
