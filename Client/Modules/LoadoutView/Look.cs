using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.LoadoutView;

/// <summary>Small helpers for building the screen from the shared graphics and theme.</summary>
internal static class Look
{
    private const int SmallestFont = 24;

    public static readonly Color NotOwned = new(0.52f, 0.48f, 0.62f);

    /// <param name="name">A name from <see cref="UiNames"/>.</param>
    public static Texture2D Ui(string name) => GD.Load<Texture2D>(AssetFolders.Ui + name);

    /// <summary>A picture at a fixed place, which lets touches through.</summary>
    public static TextureRect Picture(Texture2D? texture, Rect2 place) => new()
    {
        Texture = texture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Position = place.Position,
        Size = place.Size,
    };

    /// <summary>A centered line of text at a fixed place. Call <see cref="Fit"/> once it is in the tree.</summary>
    public static Label Line(string text, string variation, int size, Rect2 place)
    {
        var label = new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = place.Position,
            Size = place.Size,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    /// <summary>Makes the font of a one-line label smaller until the translated text fits, so long names of new pawns are not cut.</summary>
    /// <param name="size">The font size for a text that fits.</param>
    public static void Fit(Label label, int size, float width)
    {
        var text = label.Tr(label.Text).ToString();
        var needed = label.GetThemeFont("font").GetStringSize(text, fontSize: size).X + label.GetThemeConstant("outline_size");
        if (needed > width) size = Math.Max(SmallestFont, (int)(size * width / needed));
        label.AddThemeFontSizeOverride("font_size", size);
    }

    /// <summary>Removes the children at once, so the new ones are laid out without them.</summary>
    public static void Clear(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }
}
