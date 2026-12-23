using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>Card of a pawn or commander in the collection.</summary>
internal sealed partial class CollectionCard : Button
{
    private const int Width = 328;
    private const int Height = 440;
    private const int NameSize = 50;

    private Label _name = null!;

    // Godot needs a constructor without parameters.
    public CollectionCard()
    {
        CustomMinimumSize = new Vector2(Width, Height);
        // Pass lets a finger that starts on a card scroll the screen.
        MouseFilter = MouseFilterEnum.Pass;
    }

    public static CollectionCard ForPawn(PawnDefinition pawn, Texture2D? picture, bool owned, bool chosen) =>
        Create(pawn.NameKey, picture, AbilityFilter.Of(pawn.Ability).Icon, owned, chosen);

    public static CollectionCard ForCommander(CommanderDefinition commander, Texture2D? picture, bool owned, bool chosen) =>
        Create(commander.NameKey, picture, null, owned, chosen);

    public override void _Ready() => Look.Fit(_name, NameSize, Width - 44);

    private static CollectionCard Create(string name, Texture2D? picture, string? icon, bool owned, bool chosen)
    {
        var card = new CollectionCard { ThemeTypeVariation = chosen ? ThemeVariations.PawnCardChosen : ThemeVariations.PawnCard };
        card.AddChild(new Stage { Size = new Vector2(Width, Height), Shadow = new Vector2(98, 20), ShadowHeight = 138 });
        var figure = Look.Picture(picture, new Rect2(Width / 2 - 172, -68, 344, 436));
        if (!owned) figure.Modulate = Look.NotOwned;
        card.AddChild(figure);
        if (icon is not null) card.AddChild(Look.Picture(Look.Ui(icon), new Rect2(18, 20, 76, 76)));
        if (chosen) card.AddChild(Look.Picture(Look.Ui(UiNames.IconCheck), new Rect2(Width - 92, 22, 72, 72)));
        card._name = Look.Line(name, ThemeVariations.SubheadingLabel, NameSize, new Rect2(0, Height - 112, Width, 72));
        card.AddChild(card._name);
        return card;
    }
}
