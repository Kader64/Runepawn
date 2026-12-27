using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Runepawn.Contracts.Matchmaking;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Matchmaking;

public static class MatchmakingModule
{
    public static IServiceCollection AddMatchmaking(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(LeavePenalty.Load());
        services.AddSingleton<LeaveHistory>();
        services.AddHostedService(provider => provider.GetRequiredService<LeaveHistory>());
        services.AddSingleton(MatchmakingTimes.Load());
        services.AddSingleton<MatchQueue>();
        services.AddSingleton<Rooms>();
        // Scoped, because the Loadout module may register its service as scoped.
        services.AddScoped<IMatchmakingService, MatchmakingService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IServerEventHandler<PlayerConnected>, MatchmakingEvents>();
        services.AddScoped<IServerEventHandler<PlayerDisconnected>, MatchmakingEvents>();
        services.AddScoped<IServerEventHandler<MatchCreationFailed>, MatchmakingEvents>();
        services.AddScoped<IServerEventHandler<MatchCompleted>, MatchmakingEvents>();
        services.AddScoped<IServerEventHandler<PlayerLeftMatch>, MatchmakingEvents>();
        return services;
    }
}
