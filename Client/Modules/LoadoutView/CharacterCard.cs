using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.LoadoutView;

/// <summary>
/// A drawn character in the frame of its set: mountains at the back, the character, and the frame with a window over both.
/// Every drawing has the size of the window, so a new character needs no numbers here.
/// </summary>
internal sealed partial class CharacterCard : Control
{
    /// <summary>The set of a character that has none.</summary>
    private const string PlainSet = "doom";
    public const string CommanderSet = "commanders";

    private const string Folder = AssetFolders.Cards;
    /// <summary>The graphics are drawn on 240 x 322 units.</summary>
    private const float Units = 240;
    public const float Ratio = 322 / Units;

    private static readonly Rect2 Window = new(16, 16, 208, 226);
    /// <summary>In the upper corners of the window, the same distance from its top and its side, and clear of the cut corner.</summary>
    private static readonly Rect2 LeftIcon = new(28, 28, 40, 40);
    private static readonly Rect2 RightIcon = new(172, 28, 40, 40);
    /// <summary>Between the window and the lower edge of the frame.</summary>
    private static readonly Rect2 NamePlace = new(8, 246, 224, 56);
    /// <summary>The letters stand this much below the middle of their line, as a part of the font size.</summary>
    private const float LetterDrop = 0.2f;

    private readonly Label? _name;
    private readonly int _nameSize;

    public CharacterCard() { }

    /// <param name="set">Id of a set, or <see cref="CommanderSet"/>.</param>
    /// <param name="icon">Kind of the ability, a name from <see cref="UiNames"/>.</param>
    public CharacterCard(string character, string? set, string name, int nameSize, float width, string? icon = null, bool owned = true, bool chosen = false)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(width, width * Ratio);
        set = Known(set);

        var all = new Rect2(0, 0, Units, Units * Ratio);
        Add(Load($"background_{set}.svg"), Window);
        Add(Drawing(character), Window);
        Add(Load($"frame_{set}{(chosen ? "_chosen" : "")}.svg"), all);
        if (!owned) foreach (var part in GetChildren().Cast<TextureRect>()) part.Modulate = Look.NotOwned;
        if (icon is not null) Add(Look.Ui(icon), LeftIcon);
        if (chosen) Add(Look.Ui(UiNames.IconCheck), RightIcon);

        _nameSize = nameSize;
        _name = Look.Line(name, ThemeVariations.SubheadingLabel, nameSize, Scaled(NamePlace));
        _name.Position += new Vector2(0, -nameSize * LetterDrop);
        _name.AddThemeConstantOverride("outline_size", nameSize * 3 / 10);
        AddChild(_name);
    }

    /// <summary>The character alone, or <c>null</c> when it has no drawing yet.</summary>
    public static Texture2D? Drawing(string character) =>
        ResourceLoader.Exists($"{Folder}{character}.png") ? Load($"{character}.png") : null;

    /// <summary>The mountains of a set, in the proportions of the window.</summary>
    public static Texture2D Background(string? set) => Load($"background_{Known(set)}.svg");

    private static string Known(string? set) => set is not null && ResourceLoader.Exists($"{Folder}background_{set}.svg") ? set : PlainSet;

    public override void _Ready()
    {
        if (_name is not null) Look.Fit(_name, _nameSize, _name.Size.X);
    }

    private static Texture2D Load(string file) => GD.Load<Texture2D>(Folder + file);

    private void Add(Texture2D? texture, Rect2 place) => AddChild(Look.Picture(texture, Scaled(place)));

    private Rect2 Scaled(Rect2 place) => new(place.Position * Size.X / Units, place.Size * Size.X / Units);
}
