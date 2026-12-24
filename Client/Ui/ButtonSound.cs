using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// Plays the press sound for every button under one control, also for buttons added later. Add it in <c>_EnterTree</c> of a screen,
/// before its buttons are in the tree. A button in a tab with its own sound is left to the tab, so nothing sounds twice.
/// </summary>
internal sealed partial class ButtonSound(Control root) : AudioStreamPlayer
{
    private const string Group = "button_sound";

    public override void _EnterTree()
    {
        root.AddToGroup(Group);
        Name = "Click";
        Bus = AudioBuses.Effects;
        var path = $"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav";
        if (ResourceLoader.Exists(path)) Stream = GD.Load<AudioStream>(path);
        GetTree().NodeAdded += Listen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Listen;

    private void Listen(Node node)
    {
        if (node is BaseButton button && IsNearest(button)) button.ButtonDown += PlayPress;
    }

    private bool IsNearest(Node button)
    {
        var parent = button.GetParent();
        while (parent is not null && !parent.IsInGroup(Group)) parent = parent.GetParent();
        return parent == root;
    }

    private void PlayPress()
    {
        if (Stream is not null) Play();
    }
}
