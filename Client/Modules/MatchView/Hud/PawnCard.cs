using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What a pawn can do, with buttons for its legal actions. Replaces the turn controls while a pawn is selected.</summary>
internal sealed partial class PawnCard : PanelContainer
{
    private readonly PortraitStudio _portraits;
    private readonly ILocalizer _localizer;
    private readonly Func<string, string> _translate;

    private readonly TextureRect _picture = new()
    {
        CustomMinimumSize = new Vector2(150, 150),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkBegin,
    };
    private readonly TextureRect _abilityIcon = new()
    {
        CustomMinimumSize = new Vector2(56, 56),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
    };
    private readonly Label _title = HudStyle.Text(46);
    private readonly Label _subtitle = HudStyle.Text(33);
    private readonly Label _description = HudStyle.Text(34);
    private readonly Button _use = Action("matchview.card.use", "PrimaryButton");
    private readonly Button _move = Action("matchview.card.move", "PrimaryButton");
    private readonly Button _cure = Action("matchview.card.cure", "");
    private readonly Button _close = Action("matchview.card.close", "");

    public PawnCard(PortraitStudio portraits, ILocalizer localizer, Func<string, string> translate) =>
        (_portraits, _localizer, _translate) = (portraits, localizer, translate);

    public event Action? UsePressed;
    public event Action? MovePressed;
    public event Action? CurePressed;
    public event Action? ClosePressed;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", HudStyle.Box(new Color("332351"), radius: 28, margin: 24, border: new Color("4e3676"), borderWidth: 5));
        var column = HudStyle.Spaced(new VBoxContainer(), 12);
        AddChild(column);

        var top = HudStyle.Spaced(new HBoxContainer(), 20);
        top.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(top);
        top.AddChild(_picture);

        var texts = HudStyle.Spaced(new VBoxContainer(), 0);
        texts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(texts);
        _subtitle.Modulate = Palette.Gold;
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _description.VerticalAlignment = VerticalAlignment.Top;
        _description.SizeFlagsVertical = SizeFlags.ExpandFill;
        _description.ClipText = true;
        var ability = HudStyle.Spaced(new HBoxContainer(), 12);
        ability.AddChild(_abilityIcon);
        ability.AddChild(_subtitle);
        foreach (var control in new Control[] { _title, ability, _description }) texts.AddChild(control);

        var buttons = HudStyle.Spaced(new HBoxContainer(), 14);
        column.AddChild(buttons);
        foreach (var button in new[] { _move, _cure, _use, _close }) buttons.AddChild(button);
        _use.Pressed += () => UsePressed?.Invoke();
        _move.Pressed += () => MovePressed?.Invoke();
        _cure.Pressed += () => CurePressed?.Invoke();
        _close.Pressed += () => ClosePressed?.Invoke();
    }

    public bool CanUse => _use.Visible;

    /// <param name="definition"><c>null</c> until the catalog is loaded.</param>
    public void Update(PawnState pawn, bool own, PawnDefinition? definition, TurnInput input)
    {
        _picture.Texture = _portraits.Pawn(pawn.Type, own);
        _title.Text = _translate(definition?.NameKey ?? CatalogTexts.PawnName(pawn.Type));

        _abilityIcon.Texture = definition is null ? null : PortraitStudio.Ability(definition.Ability.Id);
        _abilityIcon.Visible = _abilityIcon.Texture is not null;

        var details = new List<string>();
        if (definition is not null)
        {
            details.Add(_translate(definition.Ability.NameKey));
            details.Add(_localizer.Translate("matchview.kind." + definition.Ability.Kind));
        }
        if (pawn.AbilityUsesLeft is { } uses) details.Add(_localizer.Translate("matchview.card.uses", uses));
        if (pawn.AbilityCooldownLeft > 0) details.Add(_localizer.Translate("matchview.card.cooldown", pawn.AbilityCooldownLeft));
        if (pawn.Stacks > 0) details.Add(_localizer.Translate("matchview.card.stacks", pawn.Stacks));
        foreach (var effect in pawn.Effects) details.Add(_localizer.Translate($"matchview.card.{effect.Id}", effect.TurnsLeft));
        _subtitle.Text = string.Join(" · ", details);

        _description.Text = input.IsTargeting
            ? _localizer.Translate("matchview.hint.target")
            : definition is null ? "" : _translate(definition.Ability.DescriptionKey);

        _use.Visible = input.CanUseSelected && !input.IsTargeting;
        _move.Visible = input.SelectedMove is not null && !input.IsTargeting;
        _cure.Visible = input.SelectedCure is not null && !input.IsTargeting;
        _close.Text = input.IsTargeting ? "matchview.card.cancel" : "matchview.card.close";
    }

    private static Button Action(string key, string variation) => HudStyle.Sized(new Button
    {
        Text = key,
        ThemeTypeVariation = variation,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        FocusMode = FocusModeEnum.None,
    }, 42);
}
