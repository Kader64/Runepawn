using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Plays the press sound for every button under one control, also for buttons added later.</summary>
internal sealed partial class ButtonSound(Control root) : AudioStreamPlayer
{
    public override void _EnterTree()
    {
        Bus = AudioBuses.Effects;
        var path = $"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav";
        if (ResourceLoader.Exists(path)) Stream = GD.Load<AudioStream>(path);
        GetTree().NodeAdded += Listen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Listen;

    private void Listen(Node node)
    {
        if (node is BaseButton button && root.IsAncestorOf(button)) button.ButtonDown += PlayPress;
    }

    private void PlayPress()
    {
        if (Stream is not null) Play();
    }
}
