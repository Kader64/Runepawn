using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>What the button of <see cref="DetailsSheet"/> does.</summary>
/// <param name="IsMain">The orange look, for the action the player most likely came for.</param>
internal sealed record DetailsAction(string TextKey, bool IsMain, Action Run);

/// <summary>A fact about the ability in a few words.</summary>
/// <param name="Icon">A name from <see cref="UiNames"/>, or <c>null</c>.</param>
/// <param name="IsCost">In the color that the match uses for abilities that end the turn.</param>
internal sealed record Tag(string? Icon, string Text, bool IsCost = false);

/// <summary>Window over the whole screen, the menu's bar included, that describes one pawn or commander and offers one action.</summary>
internal sealed partial class DetailsSheet : CanvasLayer
{
    private const float AlcoveHeight = 440;
    private const float SmallestAlcove = 190;
    /// <summary>Free space above the window, which the close button reaches into.</summary>
    private const float Above = 60;
    /// <summary>A commander fills the whole picture, a pawn leaves space above its head.</summary>
    private const float CommanderScale = 0.84f;
    private const float Below = 16;
    private static readonly Color Fact = new("e4d9f7");
    private static readonly Color Cost = new("ffab94");

    private Button _action = null!;
    private Control _window = null!;
    private Stage _alcove = null!;
    private Vector2 _shadow;
    private float _shadowHeight;
    private Action? _onAction;
    private string _description = "";
    private bool _detailed;
    private float _figureScale = 1;

    /// <summary>The part of the viewport without the camera cut-out and system bars. The window covers the whole screen, so App does not keep it away from them.</summary>
    public Func<Viewport, Rect2> SafeArea { get; set; } = DeviceSafeArea;

    public override void _Ready()
    {
        _window = GetNode<Control>("%Window");
        _alcove = GetNode<Stage>("%Alcove");
        (_shadow, _shadowHeight) = (_alcove.Shadow, _alcove.ShadowHeight);
        // Also when the text gets its final number of lines.
        _window.MinimumSizeChanged += FitHeight;
        GetNode<Control>("%Center").Resized += FitHeight;
        GetNode<Control>("%Picture").Draw += DrawAlcoveEdge;
        _action = GetNode<Button>("%Action");
        _action.Pressed += () =>
        {
            var action = _onAction;
            Close();
            action?.Invoke();
        };
        GetNode<Button>("%Rules").Pressed += () => ShowRules(!_detailed);
        GetNode<Button>("%Close").Pressed += Close;
        GetNode<Control>("%Shade").GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) Close();
        };
    }

    /// <summary>The menu under the window must not take a swipe for a change of tabs.</summary>
    public override void _Input(InputEvent input)
    {
        if (Visible && input is InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left })
            GetViewport().SetInputAsHandled();
    }

    public void Open(PawnDefinition pawn, string? set, Texture2D? picture, ILocalizer texts, DetailsAction? action)
    {
        _alcove.Backdrop = CharacterCard.Background(set);
        var ability = pawn.Ability;
        var tags = new List<Tag>();
        if (ability.Kind == AbilityKind.Passive) tags.Add(new(UiNames.IconPassive, texts.Translate("loadout.tag.passive")));
        else tags.AddRange(Limits("loadout.tag.charges", ability.Uses, ability.CooldownTurns, texts));
        if (ability.Kind == AbilityKind.ActiveTurn) tags.Add(new(null, texts.Translate("loadout.tag.ends_turn"), IsCost: true));
        _figureScale = 1;
        Fill(picture, pawn.NameKey, ability.NameKey, tags, texts.Translate(ability.DescriptionKey), action);
    }

    public void Open(CommanderDefinition commander, Texture2D? picture, ILocalizer texts, DetailsAction? action)
    {
        _alcove.Backdrop = CharacterCard.Background(CharacterCard.CommanderSet);
        _figureScale = CommanderScale;
        // A commander whom the player uses always has a limit.
        List<Tag> tags = commander is { Uses: null, CooldownTurns: null }
            ? [new(UiNames.IconPassive, texts.Translate("loadout.tag.passive"))]
            : Limits("loadout.tag.charges_match", commander.Uses, commander.CooldownTurns, texts);
        Fill(picture, commander.NameKey, "loadout.commander", tags,
            texts.Translate(commander.DescriptionKey), action);
    }

    public void Close() => Visible = false;

    private static List<Tag> Limits(string usesKey, int? uses, int? cooldownTurns, ILocalizer texts)
    {
        var tags = new List<Tag>();
        if (uses is { } count) tags.Add(new(UiNames.IconCharges, texts.Translate(usesKey, count)));
        if (cooldownTurns is { } turns) tags.Add(new(UiNames.IconCooldown, texts.Translate("loadout.tag.cooldown", turns)));
        if (tags.Count == 0) tags.Add(new(null, texts.Translate("loadout.tag.unlimited")));
        return tags;
    }

    private void Fill(Texture2D? picture, string name, string ability, List<Tag> tags, string description, DetailsAction? action)
    {
        GetNode<TextureRect>("%Picture").Texture = picture;
        GetNode<Label>("%Name").Text = name;
        GetNode<Label>("%Ability").Text = ability;
        _description = description;
        ShowRules(false);
        var row = GetNode<Container>("%Tags");
        Look.Clear(row);
        foreach (var tag in tags) row.AddChild(Sign(tag));

        _onAction = action?.Run;
        _action.Visible = action is not null;
        _action.Text = action?.TextKey ?? "";
        _action.ThemeTypeVariation = action is { IsMain: true } ? ThemeVariations.PrimaryButton : "";
        Visible = true;
        _alcove.QueueRedraw();
        FitHeight();
        Look.Fit(GetNode<Label>("%Name"), 92, 880);
        Look.Fit(GetNode<Label>("%Ability"), 60, 800);
    }

    /// <summary>The card first says only what the ability does. The exact rules unfold on request.</summary>
    private void ShowRules(bool detailed)
    {
        _detailed = detailed;
        GetNode<RuleText>("%Description").Show(_description, detailed);
        GetNode<Button>("%Rules").Text = detailed ? "loadout.action.less" : "loadout.action.details";
        // A container does not get lower by itself.
        _window.ResetSize();
    }

    /// <summary>An icon and a text without a frame, so the line does not look like something to press.</summary>
    private static HBoxContainer Sign(Tag tag)
    {
        var sign = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        sign.AddThemeConstantOverride("separation", 14);
        if (tag.Icon is not null)
        {
            var icon = Look.Picture(Look.Ui(tag.Icon), default);
            icon.CustomMinimumSize = new Vector2(44, 44);
            sign.AddChild(icon);
        }
        // On the light card the small text needs more contrast than in a dark panel.
        var text = Look.Line(tag.Text, ThemeVariations.NoteLabel, 42, default);
        text.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        text.AddThemeColorOverride("font_color", tag.IsCost ? Cost : Fact);
        sign.AddChild(text);
        return sign;
    }

    /// <summary>On a short screen the figure gets smaller, so the text and the button keep their size.</summary>
    private void FitHeight()
    {
        if (!Visible) return;
        var screen = GetViewport().GetVisibleRect();
        var safe = SafeArea(GetViewport());
        var center = GetNode<Control>("%Center");
        center.OffsetLeft = safe.Position.X;
        center.OffsetTop = safe.Position.Y + Above;
        center.OffsetRight = safe.End.X - screen.End.X;
        center.OffsetBottom = safe.End.Y - screen.End.Y - Below;

        var rest = _window.GetCombinedMinimumSize().Y - _alcove.CustomMinimumSize.Y;
        var height = Mathf.Clamp(safe.Size.Y - Above - Below - rest, SmallestAlcove, AlcoveHeight);
        var scale = height / AlcoveHeight;
        _alcove.CustomMinimumSize = new Vector2(_alcove.CustomMinimumSize.X, height);
        _alcove.Shadow = Vector2.Zero;
        _alcove.ShadowHeight = _shadowHeight * scale;

        // The drawing ends at the waist, on the lower edge of the alcove.
        var picture = GetNode<Control>("%Picture");
        picture.Size = new Vector2(624, 678) / 678 * height;
        picture.Position = new Vector2((_alcove.CustomMinimumSize.X - picture.Size.X) / 2, 0);
        picture.QueueRedraw();
    }

    /// <summary>The edge of the alcove, over the drawing.</summary>
    private void DrawAlcoveEdge()
    {
        const float Corner = Stage.Corner;
        var picture = GetNode<Control>("%Picture");
        var (size, at) = (_alcove.Size, -picture.Position);
        Vector2[] edge = [new(Corner, 0), new(size.X - Corner, 0), new(size.X, Corner), new(size.X, size.Y - Corner),
            new(size.X - Corner, size.Y), new(Corner, size.Y), new(0, size.Y - Corner), new(0, Corner), new(Corner, 0), new(size.X - Corner, 0)];
        picture.DrawPolyline([.. edge.Select(point => point + at)], new Color("1b1133"), 8, antialiased: true);
    }

    private static Rect2 DeviceSafeArea(Viewport viewport)
    {
        var screen = viewport.GetVisibleRect();
        var window = DisplayServer.WindowGetSize();
        var safe = DisplayServer.GetDisplaySafeArea();
        if (!OS.HasFeature("mobile") || window.X <= 0 || window.Y <= 0 || safe.Size.X <= 0 || safe.Size.Y <= 0) return screen;
        var scale = screen.Size / window;
        return new Rect2(safe.Position * scale, safe.Size * scale).Intersection(screen);
    }
}
