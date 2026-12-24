using System.Globalization;
using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>Small helpers for building screens from the shared graphics and theme.</summary>
internal static class Look
{
    private const int SmallestFont = 24;
    private static readonly NumberFormatInfo Numbers = new() { NumberGroupSeparator = "\u00a0" };

    /// <param name="name">A name from <see cref="UiNames"/>.</param>
    public static Texture2D Ui(string name) => GD.Load<Texture2D>(AssetFolders.Ui + name);

    /// <param name="name">A name from <see cref="CardNames"/>.</param>
    /// <returns><c>null</c> when a character or a set from a newer server has no picture in this version.</returns>
    public static Texture2D? CardLayer(string name) =>
        ResourceLoader.Exists(AssetFolders.Cards + name) ? GD.Load<Texture2D>(AssetFolders.Cards + name) : null;

    public static Texture2D Icon(Currency currency) => Ui(currency == Currency.Crowns ? UiNames.IconCrowns : UiNames.IconRunes);

    public static string Number(int value) => value.ToString("N0", Numbers);

    /// <summary>What limits the ability.</summary>
    public static string Icon(AbilityDefinition ability) =>
        ability.Kind == AbilityKind.Passive ? UiNames.IconPassive : Icon(ability.Uses, ability.CooldownTurns);

    public static string Icon(CommanderDefinition commander) =>
        commander is { Uses: null, CooldownTurns: null } ? UiNames.IconPassive : Icon(commander.Uses, commander.CooldownTurns);

    /// <summary>A picture at a fixed place, which lets touches through.</summary>
    public static TextureRect Picture(Texture2D? texture, Rect2 place, TextureRect.StretchModeEnum stretch = TextureRect.StretchModeEnum.KeepAspectCentered) => new()
    {
        Texture = texture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = stretch,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Position = place.Position,
        Size = place.Size,
    };

    /// <summary>A picture in a row or a column, which keeps this size there.</summary>
    public static TextureRect Symbol(Texture2D? texture, Vector2 size)
    {
        var picture = Picture(texture, default);
        picture.CustomMinimumSize = size;
        return picture;
    }

    public static Panel Plate(string variation, Rect2 place) => new()
    {
        ThemeTypeVariation = variation, Position = place.Position, Size = place.Size, MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>One line of text at a fixed place. Call <see cref="Fit"/> once it is in the tree.</summary>
    /// <param name="size"><c>null</c> keeps the size of the theme.</param>
    public static Label Line(string text, string variation, Rect2 place, int? size = null, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var label = new Label
        {
            Text = text,
            ThemeTypeVariation = variation,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = place.Position,
            Size = place.Size,
        };
        if (size is { } font) label.AddThemeFontSizeOverride("font_size", font);
        return label;
    }

    /// <summary>A number or a text that is already translated.</summary>
    public static Label Plain(string text, string variation, Rect2 place, int? size = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = Line(text, variation, place, size, align);
        label.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        return label;
    }

    /// <summary>Makes the font smaller until the translated text fits the width of its label, so long names of new pawns are not cut.</summary>
    /// <param name="size">The font size for a text that fits.</param>
    /// <param name="room">When the text has less room than its label.</param>
    public static void Fit(Label label, int size, float? room = null)
    {
        var width = room ?? label.Size.X;
        var text = label.AutoTranslateMode == Node.AutoTranslateModeEnum.Disabled ? label.Text : label.Tr(label.Text).ToString();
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

    private static string Icon(int? uses, int? cooldown) =>
        uses is not null ? UiNames.IconCharges : cooldown is not null ? UiNames.IconCooldown : UiNames.IconAll;
}
