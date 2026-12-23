using System.Diagnostics.CodeAnalysis;
using Godot;

namespace Runepawn.Client.App;

/// <summary>
/// The address of the game server. Debug builds can override the <c>runepawn/server_url</c> project setting
/// with <c>-- --server-url=…</c> or with an address saved on the device.
/// </summary>
internal static class ServerAddress
{
    private const string SavedPath = "user://server_url.txt";

    public static Uri Read()
    {
        if (OS.IsDebugBuild())
        {
            if (TryParse(CommandLine.Value("server-url"), out var argument)) return argument;
            if (FileAccess.FileExists(SavedPath) && TryParse(FileAccess.GetFileAsString(SavedPath), out var saved)) return saved;
        }

        var setting = ProjectSettings.GetSetting("runepawn/server_url").AsString();
        return TryParse(setting, out var url)
            ? url
            : throw new InvalidOperationException($"Project setting runepawn/server_url is not a valid address: {setting}");
    }

    /// <summary>Takes effect when <see cref="Main"/> starts again, because services get the address when they are created.</summary>
    public static void Save(Uri url)
    {
        using var file = FileAccess.Open(SavedPath, FileAccess.ModeFlags.Write);
        file?.StoreString(url.ToString());
    }

    /// <summary>Accepts an address without a scheme, because it is typed on a phone.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Uri? url)
    {
        url = null;
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return false;
        if (!text.Contains("://")) text = "http://" + text;
        return Uri.TryCreate(text, UriKind.Absolute, out url) && url.Scheme is "http" or "https" && url.Host != "";
    }
}
