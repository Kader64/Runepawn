using Godot;

namespace Runepawn.Client.App;

/// <summary>Developer arguments written after <c>--</c>, e.g. <c>godot --path Client -- --screen=Loadout</c>.</summary>
internal static class CommandLine
{
    public static string? Value(string name) => Find(OS.GetCmdlineUserArgs(), name);

    public static string? Find(IEnumerable<string> args, string name) =>
        args.FirstOrDefault(a => a.StartsWith($"--{name}=", StringComparison.Ordinal))?[(name.Length + 3)..];
}
