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
    private Button _action = null!;
    private Action? _onAction;

    public override void _Ready()
    {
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
        Look.Fit(GetNode<Label>("%Name"), 112, 880);
        Look.Fit(GetNode<Label>("%Ability"), 66, 700);
    }
}
