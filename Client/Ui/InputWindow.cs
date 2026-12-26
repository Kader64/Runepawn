using Godot;

namespace Runepawn.Client.Ui;

/// <summary>A <see cref="TitledWindow"/> with a line to write in. It stays above the keyboard of the phone.</summary>
internal abstract partial class InputWindow : TitledWindow
{
    private const float InputHeight = 120;

    private readonly Func<Viewport, Rect2> _device;
    private int _keyboard;

    protected InputWindow()
    {
        _device = SafeArea;
        SafeArea = AboveKeyboard;
        Input.AddThemeFontSizeOverride("font_size", TextSize.Strong);
    }

    /// <summary>The window puts it where it belongs.</summary>
    protected LineEdit Input { get; } = new()
    {
        Name = "Input", CustomMinimumSize = new Vector2(0, InputHeight), Alignment = HorizontalAlignment.Center,
        ContextMenuEnabled = false, AutoTranslateMode = AutoTranslateModeEnum.Disabled,
    };

    public override void Close()
    {
        Input.ReleaseFocus();
        base.Close();
    }

    public override void _Process(double delta)
    {
        // Without such a keyboard, as on a computer, every question about it writes a warning.
        if (!IsOpen || !DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard)) return;
        // The keyboard of the phone slides in after the window is there.
        var keyboard = DisplayServer.VirtualKeyboardGetHeight();
        if (keyboard == _keyboard) return;
        _keyboard = keyboard;
        Fit();
    }

    private Rect2 AboveKeyboard(Viewport viewport)
    {
        var safe = _device(viewport);
        var window = DisplayServer.WindowGetSize();
        if (_keyboard <= 0 || window.Y <= 0) return safe;
        var screen = viewport.GetVisibleRect();
        var top = screen.End.Y - _keyboard * screen.Size.Y / window.Y;
        return top < safe.End.Y ? new Rect2(safe.Position, new Vector2(safe.Size.X, top - safe.Position.Y)) : safe;
    }
}
