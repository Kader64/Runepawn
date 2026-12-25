using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>
/// CharacterCard of a character, put together from the layers described in <see cref="CardNames"/>. It is drawn on 240 x 322 units and scaled,
/// so all its parts keep their proportions.
/// </summary>
internal sealed partial class CharacterCard : Control
{
    private static readonly Vector2 Field = new(240, 322);
    private static readonly Rect2 Window = new(16, 16, 208, 226);
    private static readonly Rect2 ThingPlace = new(42, 54, 156, 156);
    private static readonly Rect2 IconPlace = new(28, 28, 40, 40);
    private const int NameSize = 36;
    private static readonly Rect2 NamePlace = new(8, 246, 224, 56);
    /// <summary>For a character with which the player can do nothing on this screen.</summary>
    private static readonly Color Dark = new(0.52f, 0.48f, 0.62f);
    /// <summary>For a pawn which is not in the game yet.</summary>
    private static readonly Color Unknown = new(0.45f, 0.4f, 0.62f);
    private static readonly Color Silhouette = new(0, 0, 0, 0.55f);

    private Label? _name;

    // Godot needs a constructor without parameters.
    public CharacterCard() => MouseFilter = MouseFilterEnum.Ignore;

    public static float HeightFor(float width) => Mathf.Round(width * Field.Y / Field.X);

    /// <param name="dark">The player can do nothing with it here: in the shop it is owned, in the loadout it is not.</param>
    public static CharacterCard ForPawn(PawnDefinition pawn, PawnSetId? set, float width, bool dark = false)
    {
        var card = Create(width, set, Look.CardLayer(CardNames.Figure(pawn.Id)), Window, pawn.NameKey);
        if (dark) card.Tint(Dark);
        card.AddIcon(Look.Icon(pawn.Ability));
        return card;
    }

    /// <inheritdoc cref="ForPawn"/>
    public static CharacterCard ForCommander(CommanderDefinition commander, float width, bool dark = false)
    {
        var card = Create(width, null, Look.CardLayer(CardNames.Figure(commander.Id)), Window, commander.NameKey);
        if (dark) card.Tint(Dark);
        card.AddIcon(Look.Icon(commander));
        return card;
    }

    /// <param name="name">Key of its name, or <c>null</c>.</param>
    public static CharacterCard ForComing(PawnSetId set, string? name, float width)
    {
        var card = Create(width, set, Look.CardLayer(CardNames.Figure(PawnTypes.Poisoner)), Window, name ?? "???");
        card.Tint(Unknown);
        card.GetChild<TextureRect>(1).Modulate = Silhouette;
        card.AddChild(Look.Plain("?", ThemeVariations.TitleLabel, new Rect2(16, 50, 208, 150), align: HorizontalAlignment.Center));
        return card;
    }

    /// <summary>A pawn that plays: without a name and an icon, because its uses stand in the place of the name.</summary>
    public static CharacterCard ForPlay(PawnTypeId pawn, PawnSetId? set, float width) =>
        Create(width, set, Look.CardLayer(CardNames.Figure(pawn)), Window, null);

    /// <param name="picture">Something else than a character, on the orange card.</param>
    public static CharacterCard ForThing(Texture2D picture, string name, float width) => Create(width, null, picture, ThingPlace, name);

    /// <summary>A label grows to the text it had before the theme and the font size came, but never shrinks back on its own.</summary>
    public override void _Ready()
    {
        if (_name is null) return;
        Look.Fit(_name, NameSize, NamePlace.Size.X);
        _name.Size = NamePlace.Size;
    }

    /// <param name="set"><c>null</c> gives the orange card of the commanders.</param>
    private static CharacterCard Create(float width, PawnSetId? set, Texture2D? figure, Rect2 figurePlace, string? name)
    {
        var background = set is { } id ? Look.CardLayer(CardNames.Background(id)) : null;
        var frame = set is { } other ? Look.CardLayer(CardNames.Frame(other)) : null;
        var card = new CharacterCard { Size = Field, Scale = Vector2.One * width / Field.X };
        card.AddChild(Look.Picture(background ?? Look.CardLayer(CardNames.CommanderBackground), Window));
        card.AddChild(Look.Picture(figure, figurePlace));
        card.AddChild(Look.Picture(frame ?? Look.CardLayer(CardNames.CommanderFrame), new Rect2(Vector2.Zero, Field)));
        if (name is null) return card;
        card._name = Look.Line(name, ThemeVariations.SubheadingLabel, NamePlace, NameSize);
        // The outline of the theme is for a larger text.
        card._name.AddThemeConstantOverride("outline_size", 10);
        card._name.AddThemeConstantOverride("shadow_outline_size", 10);
        card.AddChild(card._name);
        return card;
    }

    /// <summary>For a card whose state changes while it is shown.</summary>
    public void SetDark(bool dark) => Tint(dark ? Dark : Colors.White);

    /// <summary>Colors the layers that the card has so far. The name stays readable.</summary>
    private void Tint(Color color)
    {
        foreach (var layer in GetChildren().OfType<TextureRect>()) layer.Modulate = color;
    }

    private void AddIcon(string icon) => AddChild(Look.Picture(Look.Ui(icon), IconPlace));
}
