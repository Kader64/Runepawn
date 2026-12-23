using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules;

public static class GameRulesModule
{
    /// <summary>Registers <see cref="IGameRules"/>. The engine has no state of its own, so one instance serves all matches.</summary>
    public static IServiceCollection AddGameRules(this IServiceCollection services) =>
        services.AddSingleton<IGameRules>(_ => new GameRulesEngine(Rulebook.Create(GameBalance.Load())));
}
