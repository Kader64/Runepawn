using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Ui;

/// <summary>Wide button with a symbol, a name, a line of explanation and a small mark on the right.</summary>
internal sealed partial class ChoiceCard : Button
{
    /// <summary>A higher card has room for something more below this part.</summary>
    public const int Height = 168;
    /// <summary>The middle of the face, without the thick edge below it. The symbol, the two lines of text together and the mark are centered on it.</summary>
    public const int Middle = 80;

    private readonly TextureRect _symbol = Look.Picture(null, default);
    private readonly TextureRect _mark = Look.Picture(null, default);
    private readonly Label _name = CreateLabel(ThemeVariations.SubheadingLabel, TextSize.Strong);
    private readonly Label _info = CreateLabel(ThemeVariations.NoteLabel, TextSize.Note);

    public ChoiceCard() => ThemeTypeVariation = ThemeVariations.ChoiceButton;

    public override void _Ready()
    {
        Place(_symbol, new Rect2(38, Middle - 52, 104, 104));
        Place(_name, new Rect2(170, Middle - 74, -290, 76));
        Place(_info, new Rect2(170, Middle - 2, -200, 48));
        Place(_mark, new Rect2(-112, Middle - 34, 68, 68));
    }

    /// <param name="icon">One of <see cref="UiNames"/>.</param>
    public void Show(string icon, string nameKey, string infoKey) => (_symbol.Texture, _name.Text, _info.Text) = (Look.Ui(icon), nameKey, infoKey);

    /// <param name="icon">One of <see cref="UiNames"/>, or nothing.</param>
    public void ShowMark(string? icon) => _mark.Texture = icon is null ? null : Look.Ui(icon);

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
}
