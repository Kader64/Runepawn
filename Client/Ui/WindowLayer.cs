using Godot;

namespace Runepawn.Client.Ui;

/// <summary>Everything that covers the whole screen, also the bar of the menu: a shade, and no swipes for what is under it.</summary>
internal abstract partial class WindowLayer : CanvasLayer
{
    protected ColorRect Shade { get; } = new() { Name = "Shade", Color = UiColors.Shade };

    /// <summary>The menu under the window must not take a swipe for a change of tabs. A window with sliders needs the swipes itself.</summary>
    protected virtual bool TakesSwipes => true;

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        AddChild(Shade);
        Shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public override void _Input(InputEvent input)
    {
        if (Visible && TakesSwipes && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    public virtual void Close() => Visible = false;
}
