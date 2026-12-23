using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>Wide button with a symbol, a name, a line of explanation and a small mark on the right.</summary>
internal sealed partial class ChoiceCard : Button
{
    private readonly TextureRect _symbol = Picture();
    private readonly TextureRect _mark = Picture();
    private readonly Label _name = CreateLabel(ThemeVariations.SubheadingLabel, 60);
    private readonly Label _info = CreateLabel(ThemeVariations.NoteLabel, 40);

    public ChoiceCard() => ThemeTypeVariation = ThemeVariations.ChoiceButton;

    public override void _Ready()
    {
        Place(_symbol, new Rect2(38, 28, 104, 104));
        Place(_name, new Rect2(170, 20, -290, 76));
        Place(_info, new Rect2(170, 92, -200, 48));
        Place(_mark, new Rect2(-112, 44, 68, 68));
    }

    /// <param name="infoKey">Shown instead of the description of the mode.</param>
    public void ShowMode(ModeOption option, string? infoKey = null)
    {
        _symbol.Texture = GD.Load<Texture2D>(AssetFolders.Ui + option.Icon);
        (_name.Text, _info.Text) = (option.NameKey, infoKey ?? option.InfoKey);
    }

    /// <param name="icon">One of <see cref="UiNames"/>, or nothing.</param>
    public void ShowMark(string? icon) => _mark.Texture = icon is null ? null : GD.Load<Texture2D>(AssetFolders.Ui + icon);

    /// <summary>A negative position is counted from the right edge, a negative width reaches that far from it.</summary>
    private void Place(Control part, Rect2 area)
    {
        AddChild(part);
        part.AnchorLeft = area.Position.X < 0 ? 1 : 0;
        part.AnchorRight = area.Position.X < 0 || area.Size.X < 0 ? 1 : 0;
        (part.OffsetLeft, part.OffsetTop) = (area.Position.X, area.Position.Y);
        part.OffsetRight = area.Size.X < 0 ? area.Position.X + area.Size.X : area.End.X;
        part.OffsetBottom = area.End.Y;
    }

    private static Label CreateLabel(string variation, int size)
    {
        var label = new Label
        {
            ThemeTypeVariation = variation,
            VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static TextureRect Picture() => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = MouseFilterEnum.Ignore,
    };
}
