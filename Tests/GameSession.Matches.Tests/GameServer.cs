using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.GameSession.Matches.Tests;

/// <summary>The whole server with all its modules, on a free local port and an empty database.</summary>
public sealed class GameServer : IAsyncLifetime
{
    private readonly Database _database = new();

    public string ConnectionString => _database.ConnectionString;

    public Task InitializeAsync() => _database.InitializeAsync();

    public Task DisposeAsync() => _database.DisposeAsync();

    /// <param name="clock">Replaces the real clock.</param>
    public Running Start(TimeProvider? clock = null) => new(ConnectionString, clock);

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
