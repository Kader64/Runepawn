using Godot;

namespace Runepawn.Client.Ui;

/// <summary>
/// Everything that covers the whole screen, also the bar of the menu: a shade, and no swipes for what is under it. It appears and disappears
/// with a short animation. Ask <see cref="IsOpen"/> whether it is there: a window that is still disappearing is visible, but no longer open.
/// </summary>
internal abstract partial class WindowLayer : CanvasLayer
{
    /// <summary>Size of a window that starts to appear.</summary>
    private const float SmallScale = 0.92f;

    private readonly Motion _motion = new() { Name = "Motion" };
    /// <summary>0 cannot be seen and 1 is all there.</summary>
    private float _shown;

    protected ColorRect Shade { get; } = new() { Name = "Shade", Color = UiColors.Shade };

    /// <summary>The menu under the window must not take a swipe for a change of tabs. A window with sliders needs the swipes itself.</summary>
    protected virtual bool TakesSwipes => true;

    protected virtual float AppearSeconds => Motion.WindowSeconds;

    /// <summary>The player can use the window.</summary>
    public bool IsOpen { get; private set; }

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        AddChild(_motion);
        AddChild(Shade);
        Shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public override void _Input(InputEvent input)
    {
        if (IsOpen && TakesSwipes && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    /// <summary>Shows the window. One that is open already only stays.</summary>
    protected void Reveal()
    {
        if (IsOpen) return;
        IsOpen = true;
        Animate(1, AppearSeconds);
        Visible = true;
    }

    public virtual void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Animate(0, Motion.WindowSeconds, () => Visible = false);
    }

    private void Animate(float to, float seconds, Action? done = null)
    {
        var from = _shown;
        foreach (var part in Parts)
            // A touch during the end already belongs to what is under the window.
            part.MouseBehaviorRecursive = IsOpen ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
        _motion.Play(seconds, t => Show(Mathf.Lerp(from, to, Motion.Slow(t))), done);
    }

    private IEnumerable<Control> Parts => GetChildren().OfType<Control>();

    private void Show(float shown)
    {
        _shown = shown;
        var middle = GetViewport().GetVisibleRect().GetCenter();
        foreach (var part in Parts)
        {
            Motion.Fade(part, shown);
            // The shade always reaches the edges of the screen.
            if (part != Shade) Motion.Shift(part, Vector2.Zero, Mathf.Lerp(SmallScale, 1, shown), middle - part.Position);
        }
    }
}
