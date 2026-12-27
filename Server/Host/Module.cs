using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Server.Host;

/// <summary>
/// Gives the Host a module's contract. When no module implements it, the caller gets
/// <c>ServerUnavailable</c> instead of an unexplained failure.
/// </summary>
internal sealed class Module<TContract>(IServiceProvider services) where TContract : class
{
    public TContract Service => services.GetService<TContract>() ?? throw new ModuleMissingException(typeof(TContract));
}

internal sealed class ModuleMissingException(Type contract) : Exception($"No module implements {contract.Name}.");

internal static class ModuleContracts
{
    private static readonly Type[] Required =
    [
        typeof(IIdentityService), typeof(IPlayerDirectory), typeof(ILoadoutService), typeof(IEconomyService), typeof(IMatchmakingService), typeof(IRoomService),
        typeof(IGameSessionService), typeof(IStatisticsService), typeof(IGameRules), typeof(IBotPlayer),
    ];

    public static void WarnAboutMissing(IServiceProvider services, ILogger logger)
    {
        var registered = services.GetRequiredService<IServiceProviderIsService>();
        foreach (var contract in Required.Where(c => !registered.IsService(c)))
            logger.LogWarning("No module implements {Contract}. Requests that need it will fail.", contract.Name);
    }
}
