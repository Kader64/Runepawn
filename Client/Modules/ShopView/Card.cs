using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.ShopView;

/// <summary>
/// Card of a character, put together from the layers described in <see cref="CardNames"/>. It is drawn on 240 x 322 units and scaled,
/// so all its parts keep their proportions.
/// </summary>
internal sealed partial class Card : Control
{
    private static readonly Vector2 Field = new(240, 322);
    private static readonly Rect2 Window = new(16, 16, 208, 226);
    private static readonly Rect2 GiftPlace = new(42, 54, 156, 156);
    private static readonly Rect2 LeftIcon = new(22, 22, 44, 44);
    private static readonly Rect2 RightIcon = new(174, 22, 44, 44);
    private const int NameSize = 36;
    /// <summary>For a pawn which is not in the game yet.</summary>
    private static readonly Color Unknown = new(0.45f, 0.4f, 0.62f);
    private static readonly Color Silhouette = new(0, 0, 0, 0.55f);

    private Label _name = null!;

    // Godot needs a constructor without parameters.
    public Card() => MouseFilter = MouseFilterEnum.Ignore;

    public static float HeightFor(float width) => Mathf.Round(width * Field.Y / Field.X);

    public static Card ForPawn(PawnDefinition pawn, PawnSetId? set, bool owned, float width)
    {
        var card = Create(width, set, Look.CardLayer(CardNames.Figure(pawn.Id)), Window, pawn.NameKey);
        card.AddIcon(Look.Icon(pawn.Ability), LeftIcon);
        if (owned) card.AddIcon(UiNames.IconCheck, RightIcon);
        return card;
    }

    public static Card ForCommander(CommanderDefinition commander, bool owned, float width)
    {
        var card = Create(width, null, Look.CardLayer(CardNames.Figure(commander.Id)), Window, commander.NameKey);
        card.AddIcon(Look.Icon(commander), LeftIcon);
        if (owned) card.AddIcon(UiNames.IconCheck, RightIcon);
        return card;
    }

    /// <param name="name">Key of its name, or <c>null</c>.</param>
    public static Card ForComing(PawnSetId set, string? name, float width)
    {
        var card = Create(width, set, Look.CardLayer(CardNames.Figure(PawnTypes.Poisoner)), Window, name ?? "???");
        foreach (var layer in card.GetChildren().OfType<TextureRect>()) layer.Modulate = Unknown;
        card.GetChild<TextureRect>(1).Modulate = Silhouette;
        card.AddChild(Look.Plain("?", ThemeVariations.TitleLabel, new Rect2(16, 50, 208, 150), align: HorizontalAlignment.Center));
        return card;
    }

    public static Card ForGift(float width) => Create(width, null, Look.Ui(UiNames.Gift), GiftPlace, "shop.gift");

    public override void _Ready() => Look.Fit(_name, NameSize);

    /// <param name="set"><c>null</c> gives the orange card of the commanders.</param>
    private static Card Create(float width, PawnSetId? set, Texture2D? figure, Rect2 figurePlace, string name)
    {
        var background = set is { } id ? Look.CardLayer(CardNames.Background(id)) : null;
        var frame = set is { } other ? Look.CardLayer(CardNames.Frame(other)) : null;
        var card = new Card { Size = Field, Scale = Vector2.One * width / Field.X };
        card.AddChild(Look.Picture(background ?? Look.CardLayer(CardNames.CommanderBackground), Window));
        card.AddChild(Look.Picture(figure, figurePlace));
        card.AddChild(Look.Picture(frame ?? Look.CardLayer(CardNames.CommanderFrame), new Rect2(Vector2.Zero, Field)));
        card._name = Look.Line(name, ThemeVariations.SubheadingLabel, new Rect2(8, 248, 224, 56), NameSize);
        // The outline of the theme is for a larger text.
        card._name.AddThemeConstantOverride("outline_size", 10);
        card._name.AddThemeConstantOverride("shadow_outline_size", 10);
        card.AddChild(card._name);
        return card;
    }

    private void AddIcon(string icon, Rect2 place) => AddChild(Look.Picture(Look.Ui(icon), place));
}
