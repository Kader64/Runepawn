using Godot;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>Colors and card shapes of this screen. Everything else comes from the App theme.</summary>
internal static class Look
{
    public static readonly Color Cream = new(0.98f, 0.933f, 0.839f);
    public static readonly Color Stone = new(0.42f, 0.36f, 0.56f);
    public static readonly Color StoneEdge = new(0.235f, 0.184f, 0.345f);
    public static readonly Color Hollow = new(0.165f, 0.114f, 0.259f);
    public static readonly Color HollowEdge = new(0.42f, 0.33f, 0.58f);
    public static readonly Color Gold = new(0.98f, 0.78f, 0.36f);

    public static Color Of(AbilityKind kind) => kind switch
    {
        AbilityKind.Passive => new Color(0.55f, 0.92f, 0.72f),
        AbilityKind.Active => Gold,
        _ => new Color(1f, 0.67f, 0.56f),
    };

    public static string KeyOf(AbilityKind kind) => kind switch
    {
        AbilityKind.Passive => "loadout.kind.passive",
        AbilityKind.Active => "loadout.kind.active",
        _ => "loadout.kind.active_turn",
    };

    /// <summary>A slab with an arched top, like a standing runestone.</summary>
    public static StyleBoxFlat Slab(Color fill, Color edge, int arch, int outline = 0)
    {
        var box = new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = edge,
            CornerRadiusTopLeft = arch,
            CornerRadiusTopRight = arch,
            CornerRadiusBottomLeft = 20,
            CornerRadiusBottomRight = 20,
            CornerDetail = 16,
        };
        box.SetBorderWidthAll(outline);
        box.BorderWidthBottom = 10;
        return box;
    }

    public static Label Text(string text, int size, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) label.AddThemeColorOverride("font_color", c);
        return label;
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
