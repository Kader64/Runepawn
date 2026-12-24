using System.Globalization;
using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>Card of a pawn or commander in the collection.</summary>
internal sealed partial class CollectionCard : Button
{
    public const int Width = 328;
    private const int Height = 440;
    private const int NameSize = 48;
    /// <summary>In the middle of the width, at the bottom of the portrait, so that the face stays visible.</summary>
    private static readonly Rect2 PricePlace = new(48, 232, 232, 88);
    private static readonly NumberFormatInfo PriceFormat = new() { NumberGroupSeparator = "\u00a0" };

    // Godot needs a constructor without parameters.
    public CollectionCard()
    {
        CustomMinimumSize = new Vector2(Width, Height);
        // Pass lets a finger that starts on a card scroll the screen.
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <param name="set">Id of its set, if it has one.</param>
    /// <param name="price">In Crowns, for a pawn that the player can buy.</param>
    public static CollectionCard ForPawn(PawnDefinition pawn, string? set, bool owned, bool chosen, int? price)
    {
        var card = Create(new CharacterCard(pawn.Id.Value, set, pawn.NameKey, NameSize, Width, AbilityFilter.Of(pawn.Ability).Icon, owned, chosen));
        if (price is { } crowns) card.AddChild(Price(crowns));
        return card;
    }

    public static CollectionCard ForCommander(CommanderDefinition commander, bool owned, bool chosen) =>
        Create(new CharacterCard(commander.Id.Value, CharacterCard.CommanderSet, commander.NameKey, NameSize, Width, null, owned, chosen));

    /// <summary>The icon and the number start at the same place on every card.</summary>
    private static Panel Price(int crowns)
    {
        var plate = new Panel
        {
            Name = "Price", ThemeTypeVariation = ThemeVariations.PricePanel, Position = PricePlace.Position, Size = PricePlace.Size, MouseFilter = MouseFilterEnum.Ignore,
        };
        plate.AddChild(Look.Picture(Look.Ui(UiNames.IconCrowns), new Rect2(24, 12, 56, 56)));
        plate.AddChild(new Label
        {
            Text = crowns.ToString("N0", PriceFormat),
            ThemeTypeVariation = ThemeVariations.PriceLabel,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = new Vector2(96, 0),
            Size = new Vector2(PricePlace.Size.X - 96 - 16, 80),
        });
        return plate;
    }

    private static CollectionCard Create(CharacterCard look)
    {
        var card = new CollectionCard();
        foreach (var style in new[] { "normal", "hover", "pressed", "hover_pressed" }) card.AddThemeStyleboxOverride(style, new StyleBoxEmpty());
        card.AddChild(look);
        return card;
    }
}
