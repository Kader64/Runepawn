using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Runepawn.Contracts.Identity;

namespace Runepawn.Server.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentity(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IdentityDatabase>();
        services.AddSingleton<AccessTokens>();
        services.AddSingleton<IIdentityService, IdentityService>();
        services.AddSingleton<IPlayerDirectory, PlayerDirectory>();
        services.AddHostedService<SchemaSetup>();
        return services;
    }
}
