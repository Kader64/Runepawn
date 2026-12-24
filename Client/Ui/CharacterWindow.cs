using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>What the main button of <see cref="CharacterWindow"/> does. The window closes first.</summary>
/// <param name="IsMain">The orange look, for the action the player most likely came for.</param>
internal sealed record CharacterAction(string TextKey, bool IsMain, Action Run);

/// <summary>What the player can do with a character on this screen. All parts may be missing.</summary>
/// <param name="Note">Key of a sentence above the buttons. A payment has its own when this is missing.</param>
/// <param name="IsGoodNote">In green.</param>
internal sealed record CharacterOptions(CharacterAction? Action = null, Payment? Payment = null, string? Note = null, bool IsGoodNote = false);

/// <summary>
/// Describes one pawn or commander. It is the same on every screen. Only its end differs: an action for an owned character, or a
/// note and the prices.
/// </summary>
internal sealed partial class CharacterWindow : OfferWindow
{
    private const float AlcoveHeight = 440, SmallestAlcove = 190, ChipHeight = 72, ChipWidth = 440, ActionWidth = 520;

    private Alcove _alcove = null!;

    public void Open(PawnDefinition pawn, PawnSetDefinition? set, CharacterOptions options)
    {
        var ability = pawn.Ability;
        Fill(Look.CardLayer(CardNames.Figure(pawn.Id)), set is null ? null : Look.CardLayer(CardNames.Background(set.Id)), set is null ? null : (set.NameKey, new Color(set.Color)),
            pawn.NameKey, ability.NameKey, AbilityTags.Of(ability, Texts), ability.DescriptionKey, options);
    }

    public void Open(CommanderDefinition commander, CharacterOptions options) =>
        Fill(Look.CardLayer(CardNames.Figure(commander.Id)), null, ("ui.commander", UiColors.Ember), commander.NameKey, null,
            AbilityTags.Of(commander, Texts), commander.DescriptionKey, options);

    /// <param name="background"><c>null</c> gives the one of the commanders.</param>
    /// <param name="group">Where the character belongs: the set of a pawn, or the commanders.</param>
    /// <param name="ability"><c>null</c> for a commander, whose ability has no name.</param>
    private void Fill(Texture2D? figure, Texture2D? background, (string NameKey, Color Color)? group, string name, string? ability, AbilityTags tags, string descriptionKey, CharacterOptions options)
    {
        Empty();
        _alcove = new Alcove(figure, background ?? Look.CardLayer(CardNames.CommanderBackground)) { Name = "Alcove" };
        Rows.AddChild(_alcove);
        if (group is { } chip)
        {
            _alcove.AddChild(Chip(chip.NameKey, chip.Color));
            // The lower half of the plate and the usual distance below it.
            Rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, ChipHeight / 2 - Spacing.Label), MouseFilter = Control.MouseFilterEnum.Ignore });
        }
        AddTitle(name);

        if (ability is not null) AddText(ability, ThemeVariations.AccentLabel, TextSize.Strong, align: HorizontalAlignment.Left).Name = "Ability";
        Rows.AddChild(tags);
        AddRules(Texts.Translate(descriptionKey));

        if (options.Payment is { } payment) AddPaymentNote(payment, options.Note ?? "ui.buy.choose");
        else if (options.Note is { } note) AddNote(note, options.IsGoodNote);
        AddButtons(options);
        Appear();
    }

    /// <summary>One row: the prices, or what the player can do with the character.</summary>
    private void AddButtons(CharacterOptions options)
    {
        if (options.Payment is { } payment)
        {
            AddPayment(payment, AddRow("Buttons"));
            return;
        }
        if (options.Action is not { } action) return;
        var button = new Button
        {
            Name = "Action", Text = action.TextKey, ThemeTypeVariation = action.IsMain ? ThemeVariations.PrimaryButton : "",
            CustomMinimumSize = new Vector2(ActionWidth, ButtonHeight),
        };
        button.AddThemeFontSizeOverride("font_size", TextSize.Strong);
        button.Pressed += () =>
        {
            Close();
            action.Run();
        };
        AddRow("Buttons").AddChild(button);
    }

    /// <summary>The window first says only what the ability does. The exact rules unfold on request.</summary>
    private void AddRules(string description)
    {
        var rules = new RuleText { Name = "Description" };
        Rows.AddChild(rules);
        rules.Show(description, detailed: false);
        if (!description.Contains('\n')) return;
        var fold = new FoldLine { Name = "Details" };
        fold.Toggled += isUnfolded =>
        {
            rules.Show(description, isUnfolded);
            Frame.ResetSize();
        };
        Rows.AddChild(fold);
    }

    /// <summary>The name of the group, on the lower edge of the alcove.</summary>
    private static ColorPlate Chip(string nameKey, Color color)
    {
        var chip = new ColorPlate(color)
        {
            Name = "Group", Size = new Vector2(ChipWidth, ChipHeight),
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -ChipWidth / 2, OffsetRight = ChipWidth / 2, OffsetTop = -ChipHeight / 2, OffsetBottom = ChipHeight / 2,
        };
        var label = Look.Line(nameKey, ThemeVariations.SubheadingLabel, new Rect2(16, 0, ChipWidth - 32, ChipHeight), TextSize.Note);
        label.AddThemeConstantOverride("outline_size", 10);
        label.AddThemeConstantOverride("shadow_outline_size", 10);
        label.Ready += () => Look.Fit(label, TextSize.Note);
        chip.AddChild(label);
        return chip;
    }

    /// <summary>On a short screen the figure gets smaller, so the text and the buttons keep their size.</summary>
    protected override void Fit()
    {
        base.Fit();
        if (!Visible || !IsInstanceValid(_alcove)) return;
        var rest = Frame.GetCombinedMinimumSize().Y - _alcove.CustomMinimumSize.Y;
        var height = Mathf.Clamp(SafeArea(GetViewport()).Size.Y - SpaceAbove - Below - rest, SmallestAlcove, AlcoveHeight);
        _alcove.CustomMinimumSize = new Vector2(Inner, height);
    }
}

/// <summary>A niche with cut corners: a character in front of the mountains of its set.</summary>
internal sealed partial class Alcove : Control
{
    private const float Cut = 46;
    private readonly Texture2D? _figure;
    private readonly Texture2D? _background;

    public Alcove()
    {
    }

    public Alcove(Texture2D? figure, Texture2D? background)
    {
        (_figure, _background) = (figure, background);
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var shape = Shapes.CutCorners(Size, Cut);
        if (_background is not null)
        {
            // The middle of the picture, over the whole width.
            var part = Size.Y / Size.X * _background.GetWidth() / _background.GetHeight();
            Vector2[] texturePoints = [.. shape.Select(point => new Vector2(point.X / Size.X, 0.5f + (point.Y / Size.Y - 0.5f) * part))];
            DrawColoredPolygon(shape, Colors.White, texturePoints, _background);
        }
        if (_figure is not null)
        {
            // The figure is drawn for the window of a card. Its body goes down to the lower edge, away from the cut corners.
            var width = Size.Y * _figure.GetWidth() / _figure.GetHeight();
            DrawTextureRect(_figure, new Rect2((Size.X - width) / 2, 0, width, Size.Y), tile: false);
        }
        DrawPolyline([.. shape, shape[0], shape[1]], UiColors.Outline, 8, antialiased: true);
    }
}

/// <summary>A small plate in any color, e.g. of a set.</summary>
internal sealed partial class ColorPlate : Control
{
    private readonly Color _color;

    public ColorPlate()
    {
    }

    public ColorPlate(Color color)
    {
        _color = color;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var shape = Shapes.CutCorners(Size, 18);
        DrawColoredPolygon(shape, _color);
        DrawPolyline([.. shape, shape[0], shape[1]], UiColors.Outline, 8, antialiased: true);
    }
}

internal static class Shapes
{
    /// <summary>The shape of everything in the interface.</summary>
    public static Vector2[] CutCorners(Vector2 size, float cut) =>
    [
        new(cut, 0), new(size.X - cut, 0), new(size.X, cut), new(size.X, size.Y - cut),
        new(size.X - cut, size.Y), new(cut, size.Y), new(0, size.Y - cut), new(0, cut),
    ];
}
