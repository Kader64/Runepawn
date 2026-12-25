using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

public static class GameSessionModule
{
    public static IServiceCollection AddGameSession(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(MatchTiming.Default);
        services.TryAddSingleton<IRandomness, SecureRandomness>();

        services.AddSingleton<MatchResults>();
        services.AddHostedService(provider => provider.GetRequiredService<MatchResults>());
        services.AddSingleton<IMatchArchive>(provider => provider.GetRequiredService<MatchResults>());
        services.AddSingleton<LiveMatches>();
        services.AddSingleton<IGameSessionService, GameSessionService>();
        // Scoped, because other modules may register their services as scoped.
        services.AddScoped<IServerEventHandler<MatchFound>, MatchCreator>();
        return services;
    }
}
