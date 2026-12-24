using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Economy;

namespace Runepawn.Client.ShopView;

/// <summary>The plates under the cards and the ribbons above them. The distances are from <c>Docs/ui-style.md</c>.</summary>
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
    private static readonly Color Soon = new("cdbfe6");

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

    /// <summary>In the place of a price: the thing is owned, or not for sale yet.</summary>
    public static Control Status(Rect2 place, string text, bool isOwned)
    {
        var plate = Look.Plate(ThemeVariations.StatusPanel, place);
        if (isOwned) plate.AddChild(Look.Picture(Look.Ui(UiNames.IconCheck), new Rect2(28, 16, 48, 48)));
        var label = isOwned
            ? Look.Line(text, ThemeVariations.SuccessLabel, new Rect2(NumberStart - 8, 0, place.Size.X - NumberStart - 8, Face), 44, HorizontalAlignment.Left)
            : Look.Line(text, ThemeVariations.AccentLabel, new Rect2(8, 0, place.Size.X - 16, Face));
        if (isOwned)
        {
            label.AddThemeConstantOverride("outline_size", 0);
            label.AddThemeConstantOverride("shadow_outline_size", 0);
        }
        else label.AddThemeColorOverride("font_color", Soon);
        plate.AddChild(label);
        label.Ready += () => Look.Fit(label, 44);
        return plate;
    }

    /// <param name="count">E.g. "1/4" on the right. Without it the name stands in the middle.</param>
    public static Control Ribbon(string name, Color color, string? count, float width)
    {
        const float textEdge = 72, countWidth = 110;
        var place = new Rect2(0, 0, width, RibbonHeight);
        var ribbon = new Control { CustomMinimumSize = place.Size, Size = place.Size, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        var cloth = Look.Plate(ThemeVariations.SetRibbonPanel, place);
        cloth.SelfModulate = color;
        ribbon.AddChild(cloth);
        ribbon.AddChild(Look.Plate(ThemeVariations.SetRibbonTrimPanel, place));
        var label = Look.Line(name, ThemeVariations.SubheadingLabel, new Rect2(textEdge, 8, width - textEdge * 2 - (count is null ? 0 : countWidth), 98),
            align: count is null ? HorizontalAlignment.Center : HorizontalAlignment.Left);
        ribbon.AddChild(label);
        label.Ready += () => Look.Fit(label, 54);
        if (count is null) return ribbon;

        var number = Look.Plain(count, ThemeVariations.SubheadingLabel, new Rect2(width - textEdge - countWidth, 8, countWidth, 98), align: HorizontalAlignment.Right);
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
        _number = Look.Plain(text, ThemeVariations.PriceLabel, new Rect2(Vector2.Zero, place.Size), 36, HorizontalAlignment.Right);
        _number.AddThemeColorOverride("font_color", color);
        AddChild(_number);
        // Over the digits.
        var line = new Control { MouseFilter = MouseFilterEnum.Ignore };
        line.Draw += () =>
        {
            var width = _number.GetThemeFont("font").GetStringSize(_number.Text, fontSize: 36).X;
            line.DrawLine(new Vector2(Size.X - width - 4, Size.Y / 2 + 2), new Vector2(Size.X + 4, Size.Y / 2 + 2), _color, 4);
        };
        AddChild(line);
    }
}

/// <summary>How much of a currency the player has.</summary>
internal sealed partial class Balance : Panel
{
    public static readonly Vector2 PlateSize = new(328, 88);
    private readonly Label _number = Look.Plain("0", ThemeVariations.BalanceLabel, new Rect2(92, 0, PlateSize.X - 108, PlateSize.Y));

    public Balance()
    {
    }

    public Balance(Currency currency, Vector2 position)
    {
        Name = currency.ToString();
        ThemeTypeVariation = currency == Currency.Crowns ? ThemeVariations.CrownsPanel : ThemeVariations.RunesPanel;
        (Position, Size, MouseFilter) = (position, PlateSize, MouseFilterEnum.Ignore);
        AddChild(Look.Picture(Look.Icon(currency), new Rect2(12, 12, 64, 64)));
        AddChild(_number);
    }

    public string Text => _number.Text;

    public void Show(int amount) => _number.Text = Look.Number(amount);
}
