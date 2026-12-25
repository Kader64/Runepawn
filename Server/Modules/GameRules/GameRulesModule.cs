using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameRules;

public static class GameRulesModule
{
    /// <summary>Registers <see cref="IGameRules"/>. The engine has no state of its own, so one instance serves all matches.</summary>
    public static IServiceCollection AddGameRules(this IServiceCollection services) =>
        services.AddSingleton<IGameRules>(provider =>
        {
            var rulebook = Rulebook.Create(GameBalance.Load());
            // Tests and tools have no configuration, so they play by the balance file alone.
            var settings = provider.GetService<IConfiguration>()?.GetSection("GameRules");
            return new GameRulesEngine(rulebook with
            {
                Rules = rulebook.Rules.Switch(IsOn(settings, "DoubleMoves"), IsOn(settings, "TurnLimit")),
            });
        });

    private static bool IsOn(IConfigurationSection? settings, string name) => settings?[name] switch
    {
        null => true,
        var text when bool.TryParse(text, out var isOn) => isOn,
        var text => throw new InvalidOperationException($"The setting GameRules:{name} must be true or false, not \"{text}\"."),
    };
}
