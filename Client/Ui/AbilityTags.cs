using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>What limits an ability, in a few words with icons. They have no frames, so the line does not look like something to press.</summary>
internal sealed partial class AbilityTags : HBoxContainer
{
    private static readonly Vector2 IconSize = new(48, 48);

    public AbilityTags()
    {
        Name = "Tags";
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", Spacing.Loose);
    }

    public static AbilityTags Of(AbilityDefinition ability, ILocalizer texts)
    {
        var tags = new AbilityTags();
        tags.AddLimits(texts, ability.Kind == AbilityKind.Passive, "ui.tag.charges", ability.Uses, ability.CooldownTurns);
        // In the color that the match uses for abilities that end the turn.
        if (ability.Kind == AbilityKind.ActiveTurn) tags.Add(null, texts.Translate("ui.tag.ends_turn"), UiColors.Coral);
        return tags;
    }

    /// <summary>A commander whom the player uses always has a limit.</summary>
    public static AbilityTags Of(CommanderDefinition commander, ILocalizer texts)
    {
        var tags = new AbilityTags();
        tags.AddLimits(texts, commander is { Uses: null, CooldownTurns: null }, "ui.tag.charges_match", commander.Uses, commander.CooldownTurns);
        return tags;
    }

    private void AddLimits(ILocalizer texts, bool isPassive, string usesKey, int? uses, int? cooldownTurns)
    {
        if (isPassive) Add(UiNames.IconPassive, texts.Translate("ui.tag.passive"), UiColors.Pale);
        else if (uses is null && cooldownTurns is null) Add(null, texts.Translate("ui.tag.unlimited"), UiColors.Pale);
        if (isPassive) return;
        if (uses is { } count) Add(UiNames.IconCharges, texts.Translate(usesKey, count), UiColors.Pale);
        if (cooldownTurns is { } turns) Add(UiNames.IconCooldown, texts.Translate(Plurals.Key("ui.tag.cooldown", turns), turns), UiColors.Pale);
    }

    /// <param name="icon">A name from <see cref="UiNames"/>, or <c>null</c>.</param>
    private void Add(string? icon, string text, Color color)
    {
        var tag = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        tag.AddThemeConstantOverride("separation", Spacing.Label);
        if (icon is not null) tag.AddChild(Look.Symbol(Look.Ui(icon), IconSize));
        var label = Look.Plain(text, ThemeVariations.NoteLabel, default, TextSize.Text);
        label.AddThemeColorOverride("font_color", color);
        tag.AddChild(label);
        AddChild(tag);
    }
}
