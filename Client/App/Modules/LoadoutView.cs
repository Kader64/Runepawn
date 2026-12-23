using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddLoadoutView(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Loadout, "res://Modules/LoadoutView/LoadoutScreen.tscn");
        registry.AddTranslations("res://Modules/LoadoutView/Translations");
    }
}
