using Godot;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.LoadoutView;

/// <summary>Sheet over the bottom of the screen that describes one pawn or commander and offers one action.</summary>
internal sealed partial class DetailsSheet : Control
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
        GetNode<Control>("Shade").GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) Close();
        };
    }

    /// <param name="actionKey"><c>null</c> hides the action button.</param>
    public void Open(PawnDefinition pawn, Texture2D? picture, ILocalizer texts, string? actionKey, Action? onAction)
    {
        var kind = Look.KeyOf(pawn.Ability.Kind);
        Fill(picture, pawn.NameKey, pawn.Ability.NameKey, pawn.Ability.DescriptionKey,
            Limits("loadout.uses", pawn.Ability.Uses, pawn.Ability.CooldownTurns, texts));
        SetAbilityIcon(FigurePictures.Ability(pawn.Ability.Id));
        SetKind(kind, Look.Of(pawn.Ability.Kind), kind + ".hint");
        SetAction(actionKey, onAction);
    }

    public void Open(CommanderDefinition commander, Texture2D? picture, ILocalizer texts, string? actionKey, Action? onAction)
    {
        Fill(picture, commander.NameKey, null, commander.DescriptionKey,
            Limits("loadout.uses.match", commander.Uses, commander.CooldownTurns, texts));
        SetAbilityIcon(null);
        SetKind("loadout.commander", Look.Gold, "loadout.commander.hint");
        SetAction(actionKey, onAction);
    }

    public void Close() => Visible = false;

    private void Fill(Texture2D? picture, string name, string? ability, string description, string limits)
    {
        GetNode<TextureRect>("%Picture").Texture = picture;
        GetNode<Label>("%Name").Text = name;
        GetNode<Label>("%Ability").Text = ability ?? "";
        GetNode<Label>("%Ability").Visible = ability is not null;
        GetNode<Label>("%Description").Text = description;
        GetNode<Label>("%Uses").Text = limits;
        Visible = true;
    }

    private static string Limits(string usesKey, int? uses, int? cooldownTurns, ILocalizer texts)
    {
        var limits = new List<string>();
        if (uses is { } count) limits.Add(texts.Translate(usesKey, count));
        if (cooldownTurns is { } turns) limits.Add(texts.Translate("loadout.cooldown", turns));
        return limits.Count > 0 ? string.Join(" · ", limits) : "loadout.uses.unlimited";
    }

    private void SetAbilityIcon(Texture2D? icon)
    {
        var picture = GetNode<TextureRect>("%AbilityIcon");
        picture.Texture = icon;
        picture.Visible = icon is not null;
    }

    private void SetKind(string text, Color color, string hint)
    {
        var kind = GetNode<Label>("%Kind");
        kind.Text = text;
        kind.AddThemeColorOverride("font_color", color);
        GetNode<Label>("%Hint").Text = hint;
    }

    private void SetAction(string? key, Action? onAction)
    {
        _action.Visible = key is not null;
        _action.Text = key ?? "";
        _onAction = onAction;
    }
}
