using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// A window over the match, with its parts placed as in the design, 960 wide. The match goes on behind it.
/// </summary>
internal abstract partial class MatchWindow : ColorRect
{
    protected const float Width = 960;
    protected const float TextWidth = 864;
    /// <summary>Between two buttons, and between a button and the text that belongs to it.</summary>
    protected const float NearSpace = 28;
    /// <summary>The frame of the large button needs more height than this button has, so the whole button is made smaller.</summary>
    private const float PrimaryScale = 0.8f;
    private const float PrimaryHeight = 176, SecondaryHeight = 144;

    private readonly Control _content = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The player closed the window with the cross or with a touch next to it.</summary>
    protected event Action? Dismissed;

    public override void _Ready()
    {
        Color = Palette.Night with { A = 0.78f };
        Visible = false;
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        center.AddChild(_content);
        var frame = new PanelContainer { ThemeTypeVariation = ThemeVariations.SheetPanel };
        _content.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) Dismissed?.Invoke();
    }

    /// <summary>Adds the parts from the top to the bottom.</summary>
    protected abstract void Build();

    protected void SetHeight(float height) => _content.CustomMinimumSize = new Vector2(Width, height);

    protected Label AddTitle(string key, float top = 48, int size = 84, Color? color = null)
    {
        var title = HudStyle.Outlined(HudStyle.Text(size, HorizontalAlignment.Center), size / 4);
        title.AutoTranslateMode = AutoTranslateModeEnum.Always;
        title.Text = key;
        if (color is { } value) title.AddThemeColorOverride("font_color", value);
        return Add(title, top, TextWidth - 120, size * 1.1f);
    }

    protected void AddOrnament(float top) => Add(HudStyle.Picture(HudStyle.Ui(UiNames.Ornament)), top, 500, 30);

    protected Label AddText(float top, int size, Color? color = null, bool outlined = false)
    {
        var text = HudStyle.Text(size, HorizontalAlignment.Center);
        if (outlined) HudStyle.Outlined(text, 14);
        if (color is { } value) text.AddThemeColorOverride("font_color", value);
        text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return Add(text, top, TextWidth, 64);
    }

    /// <summary>The safe choice first, and below it the way out of the match.</summary>
    /// <returns>The bottom of the lower button.</returns>
    protected float AddButtons(float top, string primaryKey, Action onPrimary, string secondaryKey, Action onSecondary)
    {
        var primary = new Button { Text = primaryKey, ThemeTypeVariation = ThemeVariations.PrimaryLargeButton, FocusMode = FocusModeEnum.None };
        HudStyle.Sized(primary, 95);
        Add(primary, top, 620, PrimaryHeight, PrimaryScale).Pressed += onPrimary;

        top += PrimaryHeight + NearSpace;
        var secondary = new Button { Text = secondaryKey, FocusMode = FocusModeEnum.None };
        HudStyle.Sized(secondary, 60);
        Add(secondary, top, 520, SecondaryHeight).Pressed += onSecondary;
        return top + SecondaryHeight;
    }

    /// <summary>The cross on the corner of the frame.</summary>
    protected void AddCross()
    {
        const float touch = 144;
        var cross = new Button { Flat = true, FocusMode = FocusModeEnum.None, Name = "Close" };
        cross.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        foreach (var state in new[] { "hover", "pressed", "disabled" }) cross.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        _content.AddChild(cross);
        // The picture is smaller than the area which can be touched.
        (cross.Position, cross.Size) = (new Vector2(Width - 104 - 9, -22 - 9), Vector2.One * touch);
        var look = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        look.AddThemeStyleboxOverride("panel", GetThemeStylebox("normal", ThemeVariations.CloseButton));
        cross.AddChild(look);
        (look.Position, look.Size) = (new Vector2(9, 9), new Vector2(126, 126));
        var symbol = HudStyle.Picture(HudStyle.Ui(UiNames.IconClose));
        cross.AddChild(symbol);
        (symbol.Position, symbol.Size) = (new Vector2(46, 43), new Vector2(52, 52));
        cross.Pressed += () => Dismissed?.Invoke();
    }

    /// <summary>In the middle of the window.</summary>
    protected T Add<T>(T part, float top, float width, float height, float scale = 1) where T : Control =>
        AddAt(part, new Rect2((Width - width) / 2, top, width, height), scale);

    protected T AddAt<T>(T part, Rect2 area, float scale = 1) where T : Control
    {
        _content.AddChild(part);
        (part.Position, part.Size, part.Scale) = (area.Position, area.Size / scale, Vector2.One * scale);
        return part;
    }
}
