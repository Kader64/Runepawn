using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.Ui;

/// <summary>What <see cref="Plates.Status"/> says about a character.</summary>
internal enum PlateStatus
{
    Owned,
    /// <summary>Not for sale yet.</summary>
    Coming,
    /// <summary>In the loadout.</summary>
    Chosen,
}

/// <summary>The plates of the cards and the ribbons above them. The distances are from <c>Docs/ui-style.md</c>.</summary>
internal static class Plates
{
    public const float Height = 88;
    public const float RibbonHeight = 128;
    /// <summary>A plate has a thick lower edge, so its content is centered on the face above it.</summary>
    private const float Face = 80;
    private const float Edge = 24;
    private const float NumberStart = 96;
    private static readonly Color OldPrice = new("8a6a5a");
    private static readonly Color CannotPay = new("ff9c98");

    /// <param name="regular">The usual price of a pawn that is cheaper today.</param>
    /// <param name="canPay"><c>false</c> gives the grey plate.</param>
    public static Control Price(Rect2 place, Currency currency, int amount, int? regular, bool canPay)
    {
        var plate = Look.Plate(canPay ? ThemeVariations.PricePanel : ThemeVariations.PriceOffPanel, place);
        plate.AddChild(Look.Picture(Look.Icon(currency), new Rect2(Edge, 12, 56, 56)));
        var number = Look.Plain(Look.Number(amount), ThemeVariations.PriceLabel, new Rect2(NumberStart, 0, place.Size.X - NumberStart - 8, Face));
        if (!canPay) number.AddThemeColorOverride("font_color", CannotPay);
        plate.AddChild(number);
        if (regular is { } old) plate.AddChild(new CrossedNumber(Look.Number(old), new Rect2(place.Size.X - Edge - 120, 0, 120, Face), OldPrice));
        return plate;
    }

    /// <summary>In the place of a price.</summary>
    public static Control Status(Rect2 place, string text, PlateStatus status)
    {
        var plate = Look.Plate(ThemeVariations.StatusPanel, place);
        var label = Look.Line(text, status == PlateStatus.Owned ? ThemeVariations.SuccessLabel : ThemeVariations.AccentLabel, new Rect2(16, 0, place.Size.X - 32, Face), TextSize.Text);
        // On the dark plate the text needs no outline.
        label.AddThemeConstantOverride("outline_size", 0);
        label.AddThemeConstantOverride("shadow_outline_size", 0);
        if (status == PlateStatus.Coming) label.AddThemeColorOverride("font_color", UiColors.Quiet);
        plate.AddChild(label);
        label.Ready += () => Look.Fit(label, TextSize.Text);
        return plate;
    }

    /// <param name="count">E.g. "1/4" on the right. Without it the name stands in the middle.</param>
    public static Control Ribbon(string name, Color color, string? count, float width)
    {
        const float textEdge = 72, countWidth = 110;
        var place = new Rect2(0, 0, width, RibbonHeight);
        var ribbon = new Control { Name = "Ribbon", CustomMinimumSize = place.Size, Size = place.Size, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        var cloth = Look.Plate(ThemeVariations.SetRibbonPanel, place);
        cloth.SelfModulate = color;
        ribbon.AddChild(cloth);
        ribbon.AddChild(Look.Plate(ThemeVariations.SetRibbonTrimPanel, place));
        var label = Look.Line(name, ThemeVariations.SubheadingLabel, new Rect2(textEdge, 8, width - textEdge * 2 - (count is null ? 0 : countWidth), 98),
            align: count is null ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        label.Name = "Name";
        ribbon.AddChild(label);
        label.Ready += () => Look.Fit(label, TextSize.Subheading);
        if (count is null) return ribbon;

        var number = Look.Plain(count, ThemeVariations.SubheadingLabel, new Rect2(width - textEdge - countWidth, 8, countWidth, 98), align: HorizontalAlignment.Right);
        number.Name = "Count";
        ribbon.AddChild(number);
        // The digits of the prices, with the outline of a heading.
        number.Ready += () => number.AddThemeFontOverride("font", number.GetThemeFont("font", ThemeVariations.PriceLabel));
        return ribbon;
    }
}

/// <summary>A price that is no longer valid, with a line through it. It ends at the right edge of its place.</summary>
internal sealed partial class CrossedNumber : Control
{
    private readonly Label _number = null!;
    private readonly Color _color;

    public CrossedNumber()
    {
    }

    public CrossedNumber(string text, Rect2 place, Color color)
    {
        (Position, Size, _color, MouseFilter) = (place.Position, place.Size, color, MouseFilterEnum.Ignore);
        _number = Look.Plain(text, ThemeVariations.PriceLabel, new Rect2(Vector2.Zero, place.Size), TextSize.Small, HorizontalAlignment.Right);
        _number.AddThemeColorOverride("font_color", color);
        AddChild(_number);
        // Over the digits.
        var line = new Control { MouseFilter = MouseFilterEnum.Ignore };
        line.Draw += () =>
        {
            var width = _number.GetThemeFont("font").GetStringSize(_number.Text, fontSize: TextSize.Small).X;
            line.DrawLine(new Vector2(Size.X - width - 4, Size.Y / 2 + 2), new Vector2(Size.X + 4, Size.Y / 2 + 2), _color, 4);
        };
        AddChild(line);
    }
}
