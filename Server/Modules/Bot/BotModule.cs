using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

public static class BotModule
{
    public static IServiceCollection AddBot(this IServiceCollection services) =>
        services.AddSingleton<IBotPlayer>(_ => new WeightedBotPlayer(BotWeights.Default, BotBalance.Load(), Random.Shared));
}
