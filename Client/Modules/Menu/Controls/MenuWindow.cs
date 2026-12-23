using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>A window with a title over the whole screen, also over the tab bar. The cross, a touch next to it and the back button close it.</summary>
internal abstract partial class MenuWindow : CanvasLayer
{
    private const int Width = 960;

    private readonly PanelContainer _frame = new() { ThemeTypeVariation = ThemeVariations.SheetPanel, CustomMinimumSize = new Vector2(Width, 0) };
    private readonly VBoxContainer _rows = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly TouchButton _close = new() { Name = "Close", ThemeTypeVariation = ThemeVariations.CloseButton, Size = new Vector2(126, 126) };

    protected abstract string TitleKey { get; }

    /// <summary>Size of the window without its shade.</summary>
    public Vector2 Frame => _frame.Size;

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        var shade = new ColorRect { Color = new Color(0.063f, 0.031f, 0.125f, 0.72f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) Close();
        };

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(_frame);
        _rows.AddThemeConstantOverride("separation", 24);
        _frame.AddChild(_rows);

        var title = new Label { Text = TitleKey, ThemeTypeVariation = ThemeVariations.HeadingLabel, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 84);
        _rows.AddChild(title);
        _rows.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.Ornament),
            CustomMinimumSize = new Vector2(0, 30),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        Fill(_rows);

        AddChild(_close);
        var cross = new TextureRect
        {
            Texture = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.IconClose),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Position = new Vector2(37, 34),
            Size = new Vector2(52, 52),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _close.AddChild(cross);
        _close.Pressed += Close;
        _frame.ItemRectChanged += PlaceCross;
    }

    /// <summary>The menu under the window must not take a swipe for a change of tabs.</summary>
    public override void _Input(InputEvent input)
    {
        if (Visible && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    /// <summary>Adds what the window contains below its title.</summary>
    protected abstract void Fill(VBoxContainer rows);

    public void Open()
    {
        Visible = true;
        PlaceCross();
    }

    public void Close() => Visible = false;

    /// <summary>On the corner of the frame.</summary>
    private void PlaceCross() => _close.Position = _frame.GlobalPosition + new Vector2(_frame.Size.X - 104, -22);
}
