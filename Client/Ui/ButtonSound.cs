using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// Plays the click of every button under one control, also for buttons added later. Add it in <c>_EnterTree</c> of a screen,
/// before its buttons are in the tree. It sounds when the finger
/// leaves the button, so a touch that turns into scrolling is silent. A button in a tab with its own sound is left to the tab, so nothing sounds twice.
/// A character card is silent: give it to <see cref="Silence"/>.
/// </summary>
internal sealed partial class ButtonSound(Control root) : AudioStreamPlayer
{
    private const string Group = "button_sound";
    private const string SilentGroup = "silent_button";
    /// <summary>A screen that closes this soon after a click was closed by it.</summary>
    private const ulong JustPressedMilliseconds = 100;

    private ulong? _pressedAt;

    /// <summary>The button only reacts with its look, on every screen.</summary>
    public static void Silence(BaseButton button) => button.AddToGroup(SilentGroup);

    public override void _EnterTree()
    {
        root.AddToGroup(Group);
        Name = "Click";
        Bus = AudioBuses.Effects;
        var path = $"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav";
        if (ResourceLoader.Exists(path)) Stream = GD.Load<AudioStream>(path);
        GetTree().NodeAdded += Listen;
    }

    public override void _ExitTree()
    {
        GetTree().NodeAdded -= Listen;
        if (_pressedAt is { } pressed && Time.GetTicksMsec() - pressed < JustPressedMilliseconds) PlayWithoutScreen();
    }

    /// <summary>The button closed its screen, and the click would be cut off with it.</summary>
    private void PlayWithoutScreen()
    {
        var click = new AudioStreamPlayer { Stream = Stream, Bus = Bus, Autoplay = true };
        click.Finished += click.QueueFree;
        GetTree().Root.CallDeferred(Node.MethodName.AddChild, click);
    }

    private void Listen(Node node)
    {
        if (node is BaseButton button && IsNearest(button)) button.Pressed += () => PlayClick(button);
    }

    private bool IsNearest(Node button)
    {
        var parent = button.GetParent();
        while (parent is not null && !parent.IsInGroup(Group)) parent = parent.GetParent();
        return parent == root;
    }

    private void PlayClick(BaseButton button)
    {
        if (Stream is null || button.IsInGroup(SilentGroup)) return;
        _pressedAt = Time.GetTicksMsec();
        Play();
    }
}
