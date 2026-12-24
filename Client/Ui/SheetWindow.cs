using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>
/// A window over the whole screen, also over the bar of the menu. The cross, a touch next to it and the back button of the screen
/// that owns it close it, unless the player has to choose something in it.
/// </summary>
internal abstract partial class SheetWindow : CanvasLayer
{
    /// <summary>Width of the content.</summary>
    public const float Inner = Spacing.WindowContent;
    /// <summary>Free space above the window, which the cross reaches into, and below it.</summary>
    protected const float Above = 60, Below = 16;

    private readonly Control _center = new CenterContainer { Name = "Center", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly PanelContainer _frame = new() { Name = "Frame", ThemeTypeVariation = ThemeVariations.SheetPanel, CustomMinimumSize = new Vector2(Spacing.WindowWidth, 0) };
    private readonly TouchButton _close = new() { Name = "Close", ThemeTypeVariation = ThemeVariations.CloseButton, Size = new Vector2(126, 126), FocusMode = Control.FocusModeEnum.None };

    /// <summary>The part of the viewport without the camera cut-out and system bars. The window covers the whole screen, so App does not keep it away from them.</summary>
    public Func<Viewport, Rect2> SafeArea { get; set; } = DeviceSafeArea;

    /// <summary>The window without its shade.</summary>
    public Control Frame => _frame;

    protected VBoxContainer Rows { get; } = new() { Name = "Rows", MouseFilter = Control.MouseFilterEnum.Ignore };

    /// <summary><c>false</c> leaves out the cross, so only a button in the window closes it.</summary>
    protected virtual bool CanDismiss => true;
    /// <summary>The menu under the window must not take a swipe for a change of tabs. A window with sliders needs the swipes itself.</summary>
    protected virtual bool TakesSwipes => true;
    /// <summary>What stays free above the window.</summary>
    protected virtual float SpaceAbove => Above;

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        var shade = new ColorRect { Name = "Shade", Color = new Color(0.063f, 0.031f, 0.125f, 0.74f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } && CanDismiss) Close();
        };

        AddChild(_center);
        _center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _center.AddChild(_frame);
        Rows.AddThemeConstantOverride("separation", Spacing.Label);
        _frame.AddChild(Rows);

        _close.Visible = CanDismiss;
        AddChild(_close);
        _close.AddChild(Look.Picture(Look.Ui(UiNames.IconClose), new Rect2(37, 34, 52, 52)));
        _close.Pressed += Close;
        // On the corner of the frame.
        _frame.ItemRectChanged += () => _close.Position = _frame.GlobalPosition + new Vector2(Spacing.WindowWidth - 104, -22);
        // Also when a text gets its final number of lines.
        _frame.MinimumSizeChanged += Fit;
        shade.Resized += Fit;
    }

    public override void _Input(InputEvent input)
    {
        if (Visible && TakesSwipes && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    public virtual void Close() => Visible = false;

    protected void Appear()
    {
        Visible = true;
        Fit();
        // A container does not get lower by itself.
        _frame.ResetSize();
    }

    /// <param name="text">A key, or a text that is already translated.</param>
    protected Label AddText(string text, string variation, int size, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var label = Look.Line(text, variation, default, size, align);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(Inner, 0);
        if (color is { } own) label.AddThemeColorOverride("font_color", own);
        Rows.AddChild(label);
        return label;
    }

    /// <summary>Keeps the window in the safe area.</summary>
    protected virtual void Fit()
    {
        if (!Visible) return;
        var screen = GetViewport().GetVisibleRect();
        var safe = SafeArea(GetViewport());
        _center.OffsetLeft = safe.Position.X;
        _center.OffsetTop = safe.Position.Y + SpaceAbove;
        _center.OffsetRight = safe.End.X - screen.End.X;
        _center.OffsetBottom = safe.End.Y - screen.End.Y - Below;
    }

    private static Rect2 DeviceSafeArea(Viewport viewport)
    {
        var screen = viewport.GetVisibleRect();
        var window = DisplayServer.WindowGetSize();
        var safe = DisplayServer.GetDisplaySafeArea();
        if (!OS.HasFeature("mobile") || window.X <= 0 || window.Y <= 0 || safe.Size.X <= 0 || safe.Size.Y <= 0) return screen;
        var scale = screen.Size / window;
        return new Rect2(safe.Position * scale, safe.Size * scale).Intersection(screen);
    }
}
