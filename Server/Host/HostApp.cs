using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Json;
using Runepawn.Contracts.Server;
using Runepawn.Server.Host.Auth;
using Runepawn.Server.Host.Events;
using Runepawn.Server.Host.Health;
using Runepawn.Server.Host.Hubs;
using Runepawn.Server.Host.Rest;

namespace Runepawn.Server.Host;

internal static class HostApp
{
    public const string ConnectionStringName = "Runepawn";

    /// <summary>The largest real request is a loadout of a few hundred bytes. Login needs no token, so anyone could send more.</summary>
    public const int MaxRequestBytes = 16 * 1024;

    /// <param name="addModules">Registers the modules. Tests pass fakes here.</param>
    public static WebApplication Create(string[] args, Action<IServiceCollection> addModules)
    {
        var builder = WebApplication.CreateBuilder(args);
        var services = builder.Services;

        // ValidateOnBuild stays off, because the server must also start while some modules do not exist yet.
        builder.Host.UseDefaultServiceProvider(options => options.ValidateScopes = true);

        var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"Set the environment variable ConnectionStrings__{ConnectionStringName}.");

        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxRequestBytes);
        services.AddPlayerAuthentication();
        services.AddLoginLimit();
        services.AddTrustedProxy(builder.Configuration);
        // Everything needs a token unless the endpoint explicitly allows anonymous access.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.ConfigureHttpJsonOptions(options => ContractsJson.Configure(options.SerializerOptions));
        // Bad requests return 400 in every environment instead of throwing in Development.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        services.AddSignalR(options =>
            {
                options.AddFilter<HubReplyFilter>();
                // Lets the client notice a silent network loss well within a 20 s turn. The client's ServerTimeout
                // must stay at least twice as long.
                options.KeepAliveInterval = TimeSpan.FromSeconds(5);
                // The same in the other direction. Clients must also ping about every 5 s.
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(12);
            })
            .AddJsonProtocol(options => ContractsJson.Configure(options.PayloadSerializerOptions));
        services.AddSingleton<IUserIdProvider, PlayerUserIdProvider>();
        services.AddSingleton<PlayerConnections>();

        services.AddScoped(typeof(Module<>));
        services.AddSingleton<IServerEventBus, ServerEventBus>();
        services.AddSingleton<IPlayerNotifier, PlayerNotifier>();

        services.AddSingleton(_ => new DatabaseHealthCheck(connectionString));
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", timeout: TimeSpan.FromSeconds(3));

        addModules(services);

        var app = builder.Build();
        ModuleContracts.WarnAboutMissing(app.Services, app.Logger);

        app.UseForwardedHeaders();
        app.UseErrorResponses();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealth();
        app.MapRestApi();
        app.MapHub<PlayerHub>(GameHub.Route);
        return app;
    }
}
