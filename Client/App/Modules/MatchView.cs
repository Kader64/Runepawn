using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddMatchView(ModuleRegistry registry)
    {
        registry.AddScreen(ScreenId.Match, "res://Modules/MatchView/MatchScreen.tscn");
        registry.AddTranslations("res://Modules/MatchView/Translations");
    }
}
