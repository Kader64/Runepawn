using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>What the button of <see cref="DetailsSheet"/> does.</summary>
/// <param name="IsMain">The orange look, for the action the player most likely came for.</param>
internal sealed record DetailsAction(string TextKey, bool IsMain, Action Run);

/// <summary>Window over the whole screen, the menu's bar included, that describes one pawn or commander and offers one action.</summary>
internal sealed partial class DetailsSheet : CanvasLayer
{
    private const float AlcoveHeight = 520;
    private const float SmallestAlcove = 200;
    /// <summary>Free space above the window, which the close button reaches into.</summary>
    private const float Above = 60;
    private const float Below = 16;

    private Button _action = null!;
    private Control _window = null!;
    private Stage _alcove = null!;
    private Vector2 _shadow;
    private float _shadowHeight;
    private Action? _onAction;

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
        _action = GetNode<Button>("%Action");
        _action.Pressed += () =>
        {
            var action = _onAction;
            Close();
            action?.Invoke();
        };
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

    public void Open(PawnDefinition pawn, Texture2D? picture, ILocalizer texts, DetailsAction? action)
    {
        var ability = pawn.Ability;
        var description = texts.Translate(ability.DescriptionKey);
        if (ability.Kind == AbilityKind.ActiveTurn) description += " " + texts.Translate("loadout.ends_turn");
        Fill(picture, pawn.NameKey, AbilityFilter.Of(ability).Icon, ability.NameKey, description, Limits(ability, texts), action);
    }

    public void Open(CommanderDefinition commander, Texture2D? picture, ILocalizer texts, DetailsAction? action) =>
        Fill(picture, commander.NameKey, null, "loadout.commander", texts.Translate(commander.DescriptionKey),
            Limits("loadout.uses.match", commander.Uses, commander.CooldownTurns, texts), action);

    public void Close() => Visible = false;

    private static string Limits(AbilityDefinition ability, ILocalizer texts) => ability.Kind == AbilityKind.Passive
        ? "loadout.uses.passive"
        : Limits("loadout.uses", ability.Uses, ability.CooldownTurns, texts);

    private static string Limits(string usesKey, int? uses, int? cooldownTurns, ILocalizer texts)
    {
        var limits = new List<string>();
        if (uses is { } count) limits.Add(texts.Translate(usesKey, count));
        if (cooldownTurns is { } turns) limits.Add(texts.Translate("loadout.cooldown", turns));
        return limits.Count > 0 ? string.Join(" ", limits) : "loadout.uses.unlimited";
    }

    private void Fill(
        Texture2D? picture, string name, string? icon, string ability, string description, string limits, DetailsAction? action)
    {
        GetNode<TextureRect>("%Picture").Texture = picture;
        GetNode<Label>("%Name").Text = name;
        GetNode<TextureRect>("%Kind").Texture = icon is null ? null : Look.Ui(icon);
        GetNode<TextureRect>("%Kind").Visible = icon is not null;
        GetNode<Label>("%Ability").Text = ability;
        GetNode<Label>("%Limits").Text = limits;
        GetNode<Label>("%Description").Text = description;

        _onAction = action?.Run;
        _action.Visible = action is not null;
        _action.Text = action?.TextKey ?? "";
        _action.ThemeTypeVariation = action is { IsMain: true } ? ThemeVariations.PrimaryLargeButton : "";
        Visible = true;
        FitHeight();
        Look.Fit(GetNode<Label>("%Name"), 112, 880);
        Look.Fit(GetNode<Label>("%Ability"), 66, 700);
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
        _alcove.Shadow = _shadow * scale;
        _alcove.ShadowHeight = _shadowHeight * scale;

        // The figure stands a little in front of the alcove.
        var picture = GetNode<Control>("%Picture");
        picture.Size = new Vector2(568, 719) * scale;
        picture.Position = new Vector2((_alcove.CustomMinimumSize.X - picture.Size.X) / 2, height + 57 * scale - picture.Size.Y);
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
