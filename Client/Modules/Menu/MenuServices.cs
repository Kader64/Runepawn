using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Menu;

internal static class MenuServices
{
    public static IServiceCollection AddMenu(this IServiceCollection services) => services
        .AddSingleton<MenuStorage>()
        .AddSingleton<ISettingsStore, SettingsStore>()
        .AddSingleton<MenuAudio>()
        .AddSingleton<ConnectionStatus>()
        .AddSingleton<MatchEarnings>()
        .AddSingleton<FriendsRoom>()
        .AddTransient<GameEntry>()
        .AddSingleton(TimeProvider.System);
}
