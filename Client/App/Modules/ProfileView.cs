using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddProfileView(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Profile, "res://Modules/ProfileView/ProfileScreen.tscn");
        registry.AddTranslations("res://Modules/ProfileView/Translations");
    }
}
