using Godot;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>A card shaped like a runestone. It is used for pawns, loadout slots and commanders.</summary>
internal sealed partial class SlabButton : Button
{
    private const int Outline = 8;

    // Godot needs a constructor without parameters.
    public SlabButton()
    {
        // Pass lets a finger that starts on a card scroll the list.
        MouseFilter = MouseFilterEnum.Pass;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    public static SlabButton ForPawn(PawnDefinition pawn, Texture2D? picture, bool owned, bool inLoadout)
    {
        var card = Create(new Vector2(0, 400), Look.Stone, Look.StoneEdge, 120, inLoadout ? Look.Gold : null);
        var column = card.AddColumn();
        column.AddChild(Picture(picture, owned));
        column.AddChild(Centered(pawn.NameKey, 46));
        column.AddChild(owned
            ? Centered(inLoadout ? "loadout.card.chosen" : Look.KeyOf(pawn.Ability.Kind), 34, inLoadout ? Look.Gold : Look.Of(pawn.Ability.Kind))
            : Centered("loadout.card.locked", 34));
        return card;
    }

    /// <param name="pawn"><c>null</c> for an empty slot.</param>
    public static SlabButton ForSlot(PawnDefinition? pawn, Texture2D? picture, bool highlighted)
    {
        var card = pawn is null
            ? Create(new Vector2(0, 290), Look.Hollow, Look.HollowEdge, 95, Look.HollowEdge)
            : Create(new Vector2(0, 290), Look.Stone, Look.StoneEdge, 95, highlighted ? Look.Gold : null);
        var column = card.AddColumn();
        if (pawn is null)
        {
            var plus = Centered("+", 110, Look.HollowEdge);
            plus.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
            plus.SizeFlagsVertical = SizeFlags.ExpandFill;
            plus.VerticalAlignment = VerticalAlignment.Center;
            column.AddChild(plus);
            column.AddChild(Centered("loadout.slot.empty", 36));
        }
        else
        {
            column.AddChild(Picture(picture, true));
            column.AddChild(Centered(pawn.NameKey, 38));
        }
        return card;
    }

    /// <param name="commander"><c>null</c> when none is chosen.</param>
    public static SlabButton ForCommander(CommanderDefinition? commander, Texture2D? picture, string captionKey, bool owned, bool chosen)
    {
        var card = Create(new Vector2(0, 170), commander is null ? Look.Hollow : Look.Stone,
            commander is null ? Look.HollowEdge : Look.StoneEdge, 36, chosen ? Look.Gold : null);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 16);
        row.AddThemeConstantOverride("separation", 24);
        card.AddChild(row);

        if (commander is not null)
        {
            var portrait = Picture(picture, owned);
            portrait.CustomMinimumSize = new Vector2(140, 0);
            row.AddChild(portrait);
        }

        var texts = new VBoxContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        texts.AddThemeConstantOverride("separation", 0);
        row.AddChild(texts);
        texts.AddChild(Look.Text(captionKey, 34, chosen ? Look.Gold : null));
        texts.AddChild(Look.Text(commander?.NameKey ?? "loadout.commander.none", 52));
        return card;
    }

    private static SlabButton Create(Vector2 size, Color fill, Color edge, int arch, Color? outline)
    {
        var card = new SlabButton { CustomMinimumSize = size };
        var width = outline is null ? 0 : Outline;
        card.AddThemeStyleboxOverride("normal", Look.Slab(fill, outline ?? edge, arch, width));
        card.AddThemeStyleboxOverride("hover", Look.Slab(fill, outline ?? edge, arch, width));
        card.AddThemeStyleboxOverride("pressed", Look.Slab(fill.Darkened(0.15f), outline ?? edge, arch, width));
        var focus = Look.Slab(fill, Look.Cream, arch, 4);
        focus.DrawCenter = false;
        card.AddThemeStyleboxOverride("focus", focus);
        return card;
    }

    private VBoxContainer AddColumn()
    {
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 18);
        column.AddThemeConstantOverride("separation", 0);
        AddChild(column);
        return column;
    }

    private static TextureRect Picture(Texture2D? texture, bool owned) => new()
    {
        Texture = texture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ExpandFill,
        MouseFilter = MouseFilterEnum.Ignore,
        Modulate = owned ? Colors.White : new Color(0.25f, 0.2f, 0.35f),
    };

    private static Label Centered(string text, int size, Color? color = null)
    {
        var label = Look.Text(text, size, color);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.ClipText = true;
        return label;
    }
}
