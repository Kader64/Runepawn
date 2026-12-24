using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddShopView(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Shop, "res://Modules/ShopView/ShopScreen.tscn");
        registry.AddTranslations("res://Modules/ShopView/Translations");
    }
}
