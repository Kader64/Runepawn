using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>Plays a sound of the interface once. It is heard to its end, also when the screen that started it closes.</summary>
internal static class UiSound
{
    /// <param name="from">Any node in the tree.</param>
    /// <param name="name">A name from <see cref="SoundNames"/>.</param>
    public static void Play(Node from, string name)
    {
        var path = $"{AssetFolders.Sounds}{name}.wav";
        if (ResourceLoader.Exists(path)) Play(from, GD.Load<AudioStream>(path));
    }

    public static void Play(Node from, AudioStream sound)
    {
        var player = new AudioStreamPlayer { Stream = sound, Bus = AudioBuses.Effects, Autoplay = true };
        player.Finished += player.QueueFree;
        // The root may be busy with a change of screens.
        from.GetTree().Root.CallDeferred(Node.MethodName.AddChild, player);
    }
}
