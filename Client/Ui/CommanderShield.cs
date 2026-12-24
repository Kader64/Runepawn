using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>The commander of a loadout on a shield, as wide as the cards of its pawns but in another shape, because there is only one.</summary>
internal sealed partial class CommanderShield : Control
{
    public static readonly Vector2 Field = new(246, 340);
    private static readonly Rect2 FigurePlace = new(12, 16, 222, 241), NamePlace = new(8, 204, 230, 62);
    private const int NameSize = 36;
    /// <summary>For a shield without a commander.</summary>
    private static readonly Color Empty = new(0.32f, 0.27f, 0.44f);

    private readonly Label? _name;

    // Godot needs a constructor without parameters.
    public CommanderShield() : this(null)
    {
    }

    /// <param name="commander"><c>null</c> shows an empty shield.</param>
    public CommanderShield(CommanderDefinition? commander)
    {
        (Size, MouseFilter) = (Field, MouseFilterEnum.Ignore);
        var whole = new Rect2(Vector2.Zero, Field);
        AddChild(Look.Picture(Look.Ui(UiNames.CommanderShield), whole));
        if (commander is not null) AddChild(Look.Picture(Look.CardLayer(CardNames.Figure(commander.Id)), FigurePlace));
        AddChild(Look.Picture(Look.Ui(UiNames.CommanderShieldFront), whole));
        if (commander is null)
        {
            Modulate = Empty;
            return;
        }
        _name = Look.Line(commander.NameKey, ThemeVariations.SubheadingLabel, NamePlace, NameSize);
        // The outline of the theme is for a larger text.
        _name.AddThemeConstantOverride("outline_size", 10);
        _name.AddThemeConstantOverride("shadow_outline_size", 10);
        AddChild(_name);
    }

    public override void _Ready()
    {
        if (_name is not null) Look.Fit(_name, NameSize);
    }
}
