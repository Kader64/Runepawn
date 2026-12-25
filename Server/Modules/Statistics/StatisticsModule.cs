using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Server;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Server.Statistics;

public static class StatisticsModule
{
    public static IServiceCollection AddStatistics(this IServiceCollection services)
    {
        services.AddSingleton<StatisticsDatabase>();
        services.AddHostedService(provider => provider.GetRequiredService<StatisticsDatabase>());
        services.AddHostedService<OldMatches>();
        services.AddSingleton<IStatisticsService, StatisticsService>();
        // Scoped, because other modules may register their services as scoped.
        services.AddScoped<IServerEventHandler<MatchCompleted>, MatchRecorder>();
        services.AddScoped<IServerEventHandler<MatchPaid>, MatchRecorder>();
        return services;
    }
}
