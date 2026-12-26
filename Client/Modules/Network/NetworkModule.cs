using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Network;

internal sealed record NetworkOptions
{
    /// <summary>Address of the server, without a path.</summary>
    public required Uri ServerUrl { get; init; }

    /// <summary>File with the device secret. It must be in the app's private folder.</summary>
    public required string AccountFile { get; init; }

    /// <summary>Longest wait for one reply. After that the connection is treated as lost.</summary>
    public TimeSpan CallTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Longest silence of the server before the connection is treated as lost. The Host pings every 5 s, so this allows
    /// for one lost ping and is still shorter than a turn.
    /// </summary>
    public TimeSpan ServerTimeout { get; init; } = TimeSpan.FromSeconds(12);

    /// <summary>How often the client pings, so that the server can notice a lost client just as fast.</summary>
    public TimeSpan PingInterval { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>Logging out must not keep the player waiting when the server is away.</summary>
    public TimeSpan LogoutTimeout { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>Waits before consecutive attempts to reconnect. The last one repeats.</summary>
    public IReadOnlyList<TimeSpan> ReconnectDelays { get; init; } =
        [TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5)];
}

internal static class NetworkModule
{
    /// <summary>Needs an <see cref="IClientEventBus"/> from App.</summary>
    /// <param name="createOptions">Called on first use, because registration must also work without the engine.</param>
    public static IServiceCollection AddNetwork(this IServiceCollection services, Func<NetworkOptions> createOptions)
    {
        services.AddSingleton(_ => createOptions());
        services.AddSingleton<AccountStore>();
        services.AddSingleton<RestClient>();
        services.AddSingleton<SessionClient>();
        services.AddSingleton<GameConnection>();

        services.AddSingleton<ISessionClient>(s =>
        {
            // It opens the connection after the login, so it has to exist by then.
            s.GetRequiredService<GameConnection>();
            return s.GetRequiredService<SessionClient>();
        });
        services.AddSingleton<ILoadoutClient, LoadoutClient>();
        services.AddSingleton<IEconomyClient, EconomyClient>();
        services.AddSingleton<IProfileClient, ProfileClient>();
        services.AddSingleton<IMatchmakingClient>(s => s.GetRequiredService<GameConnection>());
        services.AddSingleton<IRoomClient>(s => s.GetRequiredService<GameConnection>());
        services.AddSingleton<IMatchClient>(s => s.GetRequiredService<GameConnection>());
        return services;
    }
}
