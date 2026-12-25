using Godot;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>The menu's file on the device. A missing or damaged file gives the defaults.</summary>
internal sealed class MenuStorage
{
    public const string DefaultPath = "user://menu.cfg";

    private readonly ConfigFile _file = new();
    private readonly string _path;

    public MenuStorage() : this(DefaultPath) { }

    public MenuStorage(string path)
    {
        _path = path;
        if (FileAccess.FileExists(path) && _file.Load(path) != Error.Ok)
        {
            GD.PushWarning($"{path} is damaged. Default settings are used.");
            _file.Clear();
        }
    }

    public ClientSettings Settings
    {
        get
        {
            // The game starts in English on every device. Polish is a choice in the settings.
            var language = Read("language", "en").AsString();
            return new ClientSettings(
                Volume("music", 0.6f),
                Volume("effects", 0.8f),
                language == "pl" ? Language.Polish : Language.English,
                Read("auto_move", false).AsBool());
        }
        set
        {
            _file.SetValue("settings", "music", value.MusicVolume);
            _file.SetValue("settings", "effects", value.EffectsVolume);
            _file.SetValue("settings", "language", value.Language == Language.Polish ? "pl" : "en");
            _file.SetValue("settings", "auto_move", value.AutoMove);
            Save();
        }
    }

    /// <summary>What the player chose to play the last time.</summary>
    public ModeChoice Mode
    {
        get
        {
            var name = Read("mode", "").AsString();
            return new ModeChoice(
                ModeOption.All.FirstOrDefault(option => option.Mode.ToString() == name) ?? ModeChoice.Default.Option,
                Math.Clamp(Read("bots", ModeChoice.Default.Bots).AsInt32(), 1, JoinQueueRequest.MaxBots));
        }
        set
        {
            _file.SetValue("settings", "mode", value.Option.Mode.ToString());
            _file.SetValue("settings", "bots", value.Bots);
            Save();
        }
    }

    private Variant Read(string key, Variant fallback) => _file.GetValue("settings", key, fallback);

    private float Volume(string key, float fallback) => Math.Clamp(Read(key, fallback).AsSingle(), 0, 1);

    private void Save()
    {
        var error = _file.Save(_path);
        if (error != Error.Ok) GD.PushError($"Cannot write {_path}: {error}");
    }
}
