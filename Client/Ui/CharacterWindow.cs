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
/// Describes one pawn or commander. It looks the same on every screen, only the buttons differ: "Details" is always there, and next
/// to it stands an action or the prices.
/// </summary>
internal sealed partial class CharacterWindow : OfferWindow
{
    private const float AlcoveHeight = 440, SmallestAlcove = 190, ChipHeight = 72, ChipWidth = 440;
    private static readonly Color Cost = new("ffab94");

    private Alcove _alcove = null!;
    private RuleText _rules = null!;
    private Button _details = null!;
    private string _description = "";
    private bool _isDetailed;

    /// <summary>A fact about the ability in a few words.</summary>
    /// <param name="Icon">A name from <see cref="UiNames"/>, or <c>null</c>.</param>
    /// <param name="IsCost">In the color that the match uses for abilities that end the turn.</param>
    private sealed record Tag(string? Icon, string Text, bool IsCost = false);

    public void Open(PawnDefinition pawn, PawnSetDefinition? set, CharacterOptions options)
    {
        var ability = pawn.Ability;
        var tags = Limits(ability.Kind == AbilityKind.Passive, "ui.tag.charges", ability.Uses, ability.CooldownTurns);
        if (ability.Kind == AbilityKind.ActiveTurn) tags.Add(new(null, Texts.Translate("ui.tag.ends_turn"), IsCost: true));
        Fill(Look.CardLayer(CardNames.Figure(pawn.Id)), set is null ? null : Look.CardLayer(CardNames.Background(set.Id)), set,
            pawn.NameKey, ability.NameKey, tags, ability.DescriptionKey, options);
    }

    public void Open(CommanderDefinition commander, CharacterOptions options) =>
        // A commander whom the player uses always has a limit.
        Fill(Look.CardLayer(CardNames.Figure(commander.Id)), null, null, commander.NameKey, "ui.commander",
            Limits(commander is { Uses: null, CooldownTurns: null }, "ui.tag.charges_match", commander.Uses, commander.CooldownTurns), commander.DescriptionKey, options);

    private List<Tag> Limits(bool isPassive, string usesKey, int? uses, int? cooldownTurns)
    {
        if (isPassive) return [new(UiNames.IconPassive, Texts.Translate("ui.tag.passive"))];
        var tags = new List<Tag>();
        if (uses is { } count) tags.Add(new(UiNames.IconCharges, Texts.Translate(usesKey, count)));
        if (cooldownTurns is { } turns) tags.Add(new(UiNames.IconCooldown, Texts.Translate("ui.tag.cooldown", turns)));
        if (tags.Count == 0) tags.Add(new(null, Texts.Translate("ui.tag.unlimited")));
        return tags;
    }

    /// <param name="background"><c>null</c> gives the one of the commanders.</param>
    private void Fill(Texture2D? figure, Texture2D? background, PawnSetDefinition? set, string name, string ability, List<Tag> tags, string descriptionKey, CharacterOptions options)
    {
        Empty();
        _alcove = new Alcove(figure, background ?? Look.CardLayer(CardNames.CommanderBackground)) { Name = "Alcove" };
        Rows.AddChild(_alcove);
        if (set is not null)
        {
            _alcove.AddChild(Chip(set));
            // The lower half of the plate and the usual distance below it.
            Rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, ChipHeight / 2 - 16), MouseFilter = Control.MouseFilterEnum.Ignore });
        }
        AddTitle(name);

        var heading = AddText(ability, ThemeVariations.AccentLabel, 58, align: HorizontalAlignment.Left);
        heading.Name = "Ability";
        var row = new HBoxContainer { Name = "Tags", MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 40);
        foreach (var tag in tags) row.AddChild(Sign(tag));
        Rows.AddChild(row);
        _description = Texts.Translate(descriptionKey);
        _rules = new RuleText { Name = "Description" };
        Rows.AddChild(_rules);

        if (options.Payment is { } payment) AddPaymentNote(payment, options.Note ?? "ui.buy.choose");
        else if (options.Note is { } note) AddNote(note, options.IsGoodNote);
        AddButtons(options);
        ShowRules(false);
        Appear();
    }

    /// <summary>Always one row. "Details" is the first and has the same width everywhere.</summary>
    private void AddButtons(CharacterOptions options)
    {
        const float third = (Inner - Gap * 2) / 3;
        var row = new HBoxContainer { Name = "Buttons", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", (int)Gap);
        _details = Button("Details", "", "", third);
        _details.Pressed += () => ShowRules(!_isDetailed);
        row.AddChild(_details);
        if (options.Payment is { } payment) AddPayment(payment, row, new Vector2(third, ButtonHeight));
        else if (options.Action is { } action)
        {
            var button = Button("Action", action.TextKey, action.IsMain ? ThemeVariations.PrimaryButton : "", Inner - Gap - third);
            button.Pressed += () =>
            {
                Close();
                action.Run();
            };
            row.AddChild(button);
        }

        var place = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddThemeConstantOverride("margin_top", 8);
        place.AddChild(row);
        Rows.AddChild(place);
    }

    private Button Button(string name, string text, string variation, float width)
    {
        var button = new Button { Name = name, Text = text, ThemeTypeVariation = variation, CustomMinimumSize = new Vector2(width, ButtonHeight) };
        button.AddThemeFontSizeOverride("font_size", 54);
        OnButton(button);
        return button;
    }

    /// <summary>The window first says only what the ability does. The exact rules unfold on request.</summary>
    private void ShowRules(bool isDetailed)
    {
        _isDetailed = isDetailed;
        _rules.Show(_description, isDetailed);
        _details.Text = isDetailed ? "ui.action.less" : "ui.action.details";
        Frame.ResetSize();
    }

    /// <summary>The name of the set, on the lower edge of the alcove.</summary>
    private static ColorPlate Chip(PawnSetDefinition set)
    {
        var chip = new ColorPlate(new Color(set.Color))
        {
            Name = "Set", Size = new Vector2(ChipWidth, ChipHeight),
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -ChipWidth / 2, OffsetRight = ChipWidth / 2, OffsetTop = -ChipHeight / 2, OffsetBottom = ChipHeight / 2,
        };
        var label = Look.Line(set.NameKey, ThemeVariations.SubheadingLabel, new Rect2(16, 0, ChipWidth - 32, ChipHeight), 40);
        label.AddThemeConstantOverride("outline_size", 10);
        label.AddThemeConstantOverride("shadow_outline_size", 10);
        label.Ready += () => Look.Fit(label, 40);
        chip.AddChild(label);
        return chip;
    }

    /// <summary>An icon and a text without a frame, so the line does not look like something to press.</summary>
    private static HBoxContainer Sign(Tag tag)
    {
        var sign = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        sign.AddThemeConstantOverride("separation", 16);
        if (tag.Icon is not null)
        {
            var icon = Look.Picture(Look.Ui(tag.Icon), default);
            icon.CustomMinimumSize = new Vector2(48, 48);
            sign.AddChild(icon);
        }
        var text = Look.Plain(tag.Text, ThemeVariations.NoteLabel, default, 44);
        text.AddThemeColorOverride("font_color", tag.IsCost ? Cost : Fact);
        sign.AddChild(text);
        return sign;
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
    private static readonly Color Outline = new("1b1133");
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
        DrawPolyline([.. shape, shape[0], shape[1]], Outline, 8, antialiased: true);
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
        DrawPolyline([.. shape, shape[0], shape[1]], new Color("1b1133"), 8, antialiased: true);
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
