using Godot;
using Runepawn.Client.Network;

namespace Runepawn.Client.App;

internal static partial class ClientModules
{
    static partial void AddNetwork(ModuleRegistry registry) => registry.Services.AddNetwork(() => new NetworkOptions
    {
        ServerUrl = registry.ServerUrl,
        AccountFile = ProjectSettings.GlobalizePath("user://account.json"),
    });
}
