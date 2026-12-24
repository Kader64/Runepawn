using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Economy;

public static class EconomyModule
{
    public static IServiceCollection AddEconomy(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(EconomyBalance.Load());
        services.AddSingleton<EconomyDatabase>();
        services.AddHostedService(provider => provider.GetRequiredService<EconomyDatabase>());
        // Scoped, because other modules may register their services as scoped.
        services.AddScoped<IEconomyService, EconomyService>();
        services.AddScoped<IServerEventHandler<MatchCompleted>, MatchRewards>();
        return services;
    }
}
