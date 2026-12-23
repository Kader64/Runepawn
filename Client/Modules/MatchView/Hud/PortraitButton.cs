using Godot;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>A button with a picture, a name and the number of uses left.</summary>
internal sealed partial class PortraitButton : Button
{
    private readonly Texture2D _texture;
    private readonly string _name;
    private readonly Label _uses = HudStyle.Text(40, HorizontalAlignment.Right);

    public PortraitButton(Texture2D texture, string name) => (_texture, _name) = (texture, name);

    public bool IsLit => ThemeTypeVariation == "PrimaryButton";

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, 196);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        FocusMode = FocusModeEnum.None;

        var picture = new TextureRect
        {
            Texture = _texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (picture.OffsetTop, picture.OffsetBottom) = (4, -54);

        var name = HudStyle.Text(34, HorizontalAlignment.Center);
        name.Text = _name;
        name.ClipText = true;
        AddChild(name);
        name.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (name.OffsetTop, name.OffsetBottom) = (-56, -10);

        AddChild(_uses);
        _uses.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (_uses.OffsetTop, _uses.OffsetRight, _uses.OffsetBottom) = (4, -16, 52);
    }

    /// <param name="uses"><c>null</c> means unlimited.</param>
    public void Show(bool isLit, bool isDim, int? uses)
    {
        ThemeTypeVariation = isLit ? "PrimaryButton" : "";
        Modulate = isDim ? new Color(0.72f, 0.72f, 0.78f) : Colors.White;
        _uses.Text = uses is null ? "" : $"×{uses}";
    }
}
