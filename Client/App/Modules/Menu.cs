using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Menu;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddMenu(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Loading, "res://Modules/Menu/LoadingScreen.tscn");
        registry.AddScreen(ScreenId.Login, "res://Modules/Menu/LoginScreen.tscn");
        registry.AddScreen(ScreenId.Home, "res://Modules/Menu/HomeScreen.tscn");
        registry.AddScreen(ScreenId.Settings, "res://Modules/Menu/SettingsScreen.tscn");
        registry.AddTranslations("res://Modules/Menu/Translations");
        registry.Services.AddMenu();
    }
}
