using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Loadout;

public static class LoadoutModule
{
    public static IServiceCollection AddLoadout(this IServiceCollection services)
    {
        services.AddSingleton(Catalog.Load());
        services.AddSingleton<LoadoutDatabase>();
        services.AddHostedService(provider => provider.GetRequiredService<LoadoutDatabase>());

        services.AddSingleton<LoadoutService>();
        services.AddSingleton<ILoadoutService>(provider => provider.GetRequiredService<LoadoutService>());
        services.AddSingleton<IServerEventHandler<PlayerRegistered>>(provider => provider.GetRequiredService<LoadoutService>());
        return services;
    }
}
