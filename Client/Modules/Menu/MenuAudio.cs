using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Menu music. The player lives outside the screens, so the music does not restart between them.</summary>
internal sealed class MenuAudio : IDisposable
{
    private const float FadeSeconds = 0.6f;

    private AudioStreamPlayer? _music;
    private Tween? _fade;

    /// <summary>Starts the music if it is not playing.</summary>
    public void PlayMusic(Control screen)
    {
        _music ??= AddPlayer(screen, "MenuMusic", "res://Modules/Menu/Sounds/menu_music.ogg", AudioBuses.Music);

        _fade?.Kill();
        _music.VolumeLinear = 1;
        if (_music.IsInsideTree() && !_music.Playing) _music.Play();
        else _music.Autoplay = true;
    }

    /// <summary>Call before leaving the menu for a match.</summary>
    public void StopMusic()
    {
        if (_music is null || !_music.IsInsideTree()) return;
        _fade?.Kill();
        _fade = _music.CreateTween();
        _fade.TweenProperty(_music, "volume_linear", 0.0f, FadeSeconds);
        _fade.TweenCallback(Callable.From(_music.Stop));
    }

    /// <summary>Plays from the beginning, for a player who logged out.</summary>
    public void RestartMusic()
    {
        if (_music is null || !_music.IsInsideTree()) return;
        _fade?.Kill();
        _music.VolumeLinear = 1;
        _music.Play();
    }

    /// <summary>
    /// The player is outside the scene of the game, so it would play on next to the music of a game started again.
    /// App closes the services on another thread, so the node is freed later on the main one.
    /// </summary>
    public void Dispose()
    {
        if (GodotObject.IsInstanceValid(_music)) _music!.CallDeferred(Node.MethodName.QueueFree);
        _music = null;
    }

    private static AudioStreamPlayer AddPlayer(Control screen, string name, string path, string bus)
    {
        var player = new AudioStreamPlayer { Name = name, Stream = GD.Load<AudioStream>(path), Bus = bus };
        // The root may be busy adding the screen itself.
        screen.GetTree().Root.CallDeferred(Node.MethodName.AddChild, player);
        return player;
    }
}
