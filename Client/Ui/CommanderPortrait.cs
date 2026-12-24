using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>Picture of the commander of a loadout: as wide as the cards of its pawns, but oblong and in gold, because there is only one.</summary>
internal sealed partial class CommanderPortrait : Control
{
    public static readonly Vector2 Field = new(246, 216);
    /// <summary>The figure is larger than its window, which cuts it off at the bottom.</summary>
    private static readonly Rect2 Window = new(14, 14, 218, 188), FigurePlace = new(-1, 2, 220, 240);
    /// <summary>Part of the picture of a recess that keeps its shape, with the cut corners.</summary>
    private const int RecessCorner = 48;

    // Godot needs a constructor without parameters.
    public CommanderPortrait() : this(null)
    {
    }

    /// <param name="commander"><c>null</c> shows an empty recess, like the one in place of a pawn.</param>
    public CommanderPortrait(CommanderDefinition? commander)
    {
        (Size, MouseFilter) = (Field, MouseFilterEnum.Ignore);
        if (commander is null)
        {
            AddChild(new NinePatchRect
            {
                Name = "Recess", Texture = Look.Ui(UiNames.CardSlot), Size = Field, MouseFilter = MouseFilterEnum.Ignore,
                PatchMarginLeft = RecessCorner, PatchMarginTop = RecessCorner, PatchMarginRight = RecessCorner, PatchMarginBottom = RecessCorner,
            });
            return;
        }
        var whole = new Rect2(Vector2.Zero, Field);
        AddChild(Look.Picture(Look.Ui(UiNames.CommanderPortrait), whole));
        var window = new Control { Position = Window.Position, Size = Window.Size, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        window.AddChild(Look.Picture(Look.CardLayer(CardNames.Figure(commander.Id)), FigurePlace));
        AddChild(window);
        AddChild(Look.Picture(Look.Ui(UiNames.CommanderPortraitFront), whole));
    }
}
