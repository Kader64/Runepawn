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
    private const int NameSize = 50;
    private const int IconSize = 64;
    /// <summary>From the edges of the card to the middle of an icon, the same in both directions.</summary>
    private const int IconInset = 62;

    private static readonly Rect2 PricePlace = new(44, 232, 240, 88);
    private static readonly NumberFormatInfo PriceFormat = new() { NumberGroupSeparator = "\u00a0" };

    private Label _name = null!;

    // Godot needs a constructor without parameters.
    public CollectionCard()
    {
        CustomMinimumSize = new Vector2(Width, Height);
        // Pass lets a finger that starts on a card scroll the screen.
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <param name="price">In Crowns, for a pawn that the player can buy.</param>
    public static CollectionCard ForPawn(PawnDefinition pawn, Texture2D? picture, bool owned, bool chosen, int? price)
    {
        var card = Create(pawn.NameKey, picture, AbilityFilter.Of(pawn.Ability).Icon, owned, chosen);
        if (price is { } crowns) card.AddChild(Price(crowns));
        return card;
    }

    public static CollectionCard ForCommander(CommanderDefinition commander, Texture2D? picture, bool owned, bool chosen) =>
        Create(commander.NameKey, picture, null, owned, chosen);

    public override void _Ready() => Look.Fit(_name, NameSize, Width - 44);

    private static Rect2 IconPlace(bool isLeft)
    {
        var middle = new Vector2(isLeft ? IconInset : Width - IconInset, IconInset);
        return new Rect2(middle - Vector2.One * IconSize / 2, Vector2.One * IconSize);
    }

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

    private static CollectionCard Create(string name, Texture2D? picture, string? icon, bool owned, bool chosen)
    {
        var card = new CollectionCard { ThemeTypeVariation = chosen ? ThemeVariations.PawnCardChosen : ThemeVariations.PawnCard };
        card.AddChild(new Stage { Size = new Vector2(Width, Height), Shadow = new Vector2(98, 20), ShadowHeight = 138 });
        var figure = Look.Picture(picture, new Rect2(Width / 2 - 172, -68, 344, 436));
        if (!owned) figure.Modulate = Look.NotOwned;
        card.AddChild(figure);
        if (icon is not null) card.AddChild(Look.Picture(Look.Ui(icon), IconPlace(isLeft: true)));
        if (chosen) card.AddChild(Look.Picture(Look.Ui(UiNames.IconCheck), IconPlace(isLeft: false)));
        card._name = Look.Line(name, ThemeVariations.SubheadingLabel, NameSize, new Rect2(0, Height - 112, Width, 72));
        card.AddChild(card._name);
        return card;
    }
}
