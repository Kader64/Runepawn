namespace Runepawn.Client.App;

/// <summary>
/// The list of client modules. Each module implements its own method in <c>App/Modules/&lt;Module&gt;.cs</c>.
/// The compiler drops the call when that file does not exist, so modules can be added in parallel
/// and in any order without editing this file.
/// </summary>
internal static partial class ClientModules
{
    public static void AddAll(ModuleRegistry registry)
    {
        AddNetwork(registry);
        AddMenu(registry);
        AddLoadoutView(registry);
        AddMatchView(registry);
        AddShopView(registry);
        AddProfileView(registry);
    }

    static partial void AddNetwork(ModuleRegistry registry);
    static partial void AddMenu(ModuleRegistry registry);
    static partial void AddLoadoutView(ModuleRegistry registry);
    static partial void AddMatchView(ModuleRegistry registry);
    static partial void AddShopView(ModuleRegistry registry);
    static partial void AddProfileView(ModuleRegistry registry);
}
