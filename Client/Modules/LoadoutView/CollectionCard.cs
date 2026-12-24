using System.Globalization;
using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>Card of a pawn or commander in the collection.</summary>
internal sealed partial class CollectionCard : CardButton
{
    public const int Width = 328;
    private const int Height = 440;
    private const int NameSize = 48;
    private const int PlateTextSize = 44;
    /// <summary>For the price or the state. In the middle of the width, at the bottom of the portrait, so that the face stays visible.</summary>
    private static readonly Rect2 PlatePlace = new(48, 232, 232, 88);
    private static readonly NumberFormatInfo PriceFormat = new() { NumberGroupSeparator = "\u00a0" };

    // Godot needs a constructor without parameters.
    public CollectionCard() => CustomMinimumSize = new Vector2(Width, Height);

    /// <param name="set">Id of its set, if it has one.</param>
    /// <param name="price">In Crowns, for a pawn that the player can buy.</param>
    public static CollectionCard ForPawn(PawnDefinition pawn, string? set, bool owned, bool chosen, int? price) =>
        Create(new CharacterCard(pawn.Id.Value, set, pawn.NameKey, NameSize, Width, AbilityFilter.Of(pawn.Ability).Icon, owned, chosen), chosen, price);

    /// <param name="price">In Crowns, for a commander that the player can buy.</param>
    public static CollectionCard ForCommander(CommanderDefinition commander, bool owned, bool chosen, int? price) =>
        Create(new CharacterCard(commander.Id.Value, CharacterCard.CommanderSet, commander.NameKey, NameSize, Width, null, owned, chosen), chosen, price);

    /// <summary>The icon and the number start at the same place on every card.</summary>
    private static Panel Price(int crowns)
    {
        var plate = Plate("Price", ThemeVariations.PricePanel);
        plate.AddChild(Look.Picture(Look.Ui(UiNames.IconCrowns), new Rect2(24, 12, 56, 56)));
        plate.AddChild(new Label
        {
            Text = crowns.ToString("N0", PriceFormat),
            ThemeTypeVariation = ThemeVariations.PriceLabel,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = new Vector2(96, 0),
            Size = new Vector2(PlatePlace.Size.X - 96 - 16, 80),
        });
        return plate;
    }

    private static Panel ChosenMark()
    {
        var plate = Plate("Chosen", ThemeVariations.StatusPanel);
        // The plate has a thick lower edge, so the text is centered on the face above it.
        var text = Look.Line("loadout.chosen", ThemeVariations.AccentLabel, PlateTextSize, new Rect2(8, 0, PlatePlace.Size.X - 16, 80));
        text.Ready += () => Look.Fit(text, PlateTextSize, text.Size.X);
        plate.AddChild(text);
        return plate;
    }

    private static Panel Plate(string name, string variation) => new()
    {
        Name = name, ThemeTypeVariation = variation, Position = PlatePlace.Position, Size = PlatePlace.Size, MouseFilter = MouseFilterEnum.Ignore,
    };

    private static CollectionCard Create(CharacterCard look, bool chosen, int? price)
    {
        var card = new CollectionCard();
        card.AddChild(look);
        if (chosen) card.AddChild(ChosenMark());
        else if (price is { } crowns) card.AddChild(Price(crowns));
        return card;
    }
}
