using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Menu music and clicks. The player nodes live outside the screens, so the music does not restart between them.</summary>
internal sealed class MenuAudio
{
    private const float FadeSeconds = 0.6f;

    private AudioStreamPlayer? _music;
    private AudioStreamPlayer? _click;
    private Tween? _fade;

    /// <summary>Starts the music if it is not playing and gives a click to every button under <paramref name="screen"/>.</summary>
    public void Attach(Control screen)
    {
        _music ??= AddPlayer(screen, "MenuMusic", "res://Modules/Menu/Sounds/menu_music.ogg", AudioBuses.Music);
        _click ??= AddPlayer(screen, "MenuClick", "res://Modules/Menu/Sounds/click.wav", AudioBuses.Effects);

        foreach (var node in screen.FindChildren("*", nameof(BaseButton), owned: false))
            ((BaseButton)node).ButtonDown += () => _click.Play();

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

    private static AudioStreamPlayer AddPlayer(Control screen, string name, string path, string bus)
    {
        var player = new AudioStreamPlayer { Name = name, Stream = GD.Load<AudioStream>(path), Bus = bus };
        // The root may be busy adding the screen itself.
        screen.GetTree().Root.CallDeferred(Node.MethodName.AddChild, player);
        return player;
    }
}
