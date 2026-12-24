using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What a pawn can do, with buttons for its legal actions. Replaces the cards and the big button while a pawn is selected.</summary>
internal sealed partial class PawnCard : PanelContainer
{
    private const int PictureWidth = 210, FrameEdge = 48;
    /// <summary>What the picture leaves, so that the card is as wide as the other panels.</summary>
    private const int TextWidth = Spacing.ScreenContent - 2 * FrameEdge - PictureWidth - Spacing.Parts;
    /// <summary>On the shortest screen.</summary>
    private const int DescriptionHeight = 162;
    private const int LineSpacing = -8;
    private const int ButtonHeight = 144;

    private readonly PortraitStudio _portraits;
    private readonly ILocalizer _localizer;
    private readonly Func<string, string> _translate;

    private readonly Portrait _picture = new(1.35f) { CustomMinimumSize = new Vector2(PictureWidth, 290) };
    private readonly Label _title = new() { ThemeTypeVariation = ThemeVariations.HeadingLabel, AutoTranslateMode = AutoTranslateModeEnum.Disabled };
    private readonly UseMarks _uses = new(TextSize.Text);
    private readonly Label _details = HudStyle.Text(TextSize.Note);
    private readonly Label _description = HudStyle.Text(TextSize.Text);
    private readonly Button _use = Action("matchview.card.use", ThemeVariations.PrimaryButton, TextSize.Strong, weight: 2);
    private readonly Button _move = Action("matchview.card.move", ThemeVariations.PrimaryButton, TextSize.Strong, weight: 2);
    private readonly Button _cure = Action("matchview.card.cure", ThemeVariations.PrimaryButton, TextSize.Strong, weight: 2);
    private readonly Button _close = Action("matchview.card.back", "", TextSize.Strong, weight: 1);
    private int _descriptionHeight = DescriptionHeight;

    public PawnCard(PortraitStudio portraits, ILocalizer localizer, Func<string, string> translate) =>
        (_portraits, _localizer, _translate) = (portraits, localizer, translate);

    public event Action? UsePressed;
    public event Action? MovePressed;
    public event Action? CurePressed;
    public event Action? ClosePressed;

    public override void _Ready()
    {
        ThemeTypeVariation = ThemeVariations.SheetPanel;
        var column = HudStyle.Spaced(new VBoxContainer(), Spacing.Small);
        AddChild(column);

        var top = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        column.AddChild(top);
        top.AddChild(_picture);

        var texts = HudStyle.Spaced(new VBoxContainer(), 0);
        texts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(texts);
        HudStyle.Sized(_title, TextSize.Strong);
        _title.AddThemeColorOverride("font_color", UiColors.Amber);
        // Not ClipText, which also cuts the outline of the first letter.
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        texts.AddChild(_title);

        var state = HudStyle.Spaced(new HBoxContainer(), Spacing.Label);
        state.AddChild(_uses);
        _details.AddThemeColorOverride("font_color", UiColors.Coral);
        _details.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _details.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        state.AddChild(_details);
        texts.AddChild(state);

        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _description.VerticalAlignment = VerticalAlignment.Center;
        _description.CustomMinimumSize = new Vector2(TextWidth, _descriptionHeight);
        _description.AddThemeConstantOverride("line_spacing", LineSpacing);
        texts.AddChild(_description);

        var buttons = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        buttons.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(buttons);
        foreach (var button in new[] { _use, _move, _cure, _close }) buttons.AddChild(button);
        _use.Pressed += () => UsePressed?.Invoke();
        _move.Pressed += () => MovePressed?.Invoke();
        _cure.Pressed += () => CurePressed?.Invoke();
        _close.Pressed += () => ClosePressed?.Invoke();
    }

    /// <summary>Taller screens give the description more room, so its letters can be larger.</summary>
    public void SetExtraHeight(float height)
    {
        _descriptionHeight = DescriptionHeight + (int)height;
        _description.CustomMinimumSize = new Vector2(TextWidth, _descriptionHeight);
        ShowDescription(_description.Text);
    }

    public bool CanUse => _use.Visible;

    /// <param name="definition"><c>null</c> until the catalog is loaded.</param>
    public void Update(PawnState pawn, Color owner, PawnDefinition? definition, TurnInput input)
    {
        _picture.Texture = _portraits.Pawn(pawn.Type, owner);
        _title.Text = _translate(definition?.Ability.NameKey ?? CatalogTexts.PawnName(pawn.Type));
        _uses.Show(pawn.AbilityUsesLeft, pawn.AbilityUses, pawn.AbilityCooldownTurns is not null, pawn.AbilityCooldownLeft);

        var details = new List<string>();
        if (definition is not null) details.Add(_localizer.Translate("matchview.kind." + definition.Ability.Kind));
        if (pawn.AbilityCooldownLeft > 0) details.Add(_localizer.Translate("matchview.card.cooldown", pawn.AbilityCooldownLeft));
        if (pawn.Stacks > 0) details.Add(_localizer.Translate("matchview.card.stacks", pawn.Stacks));
        foreach (var effect in pawn.Effects) details.Add(_localizer.Translate($"matchview.card.{effect.Id}", effect.TurnsLeft));
        _details.Text = string.Join(" · ", details);

        ShowDescription(input.IsTargeting
            ? _localizer.Translate("matchview.hint.target")
            : definition is null ? "" : Effect(_translate(definition.Ability.DescriptionKey)));

        _use.Visible = input.CanUseSelected && !input.IsTargeting;
        _move.Visible = input.SelectedMove is not null && !input.IsTargeting;
        _cure.Visible = input.SelectedCure is not null && !input.IsTargeting;
        _close.Text = input.IsTargeting ? "matchview.card.cancel" : "matchview.card.back";
    }

    /// <summary>The first line of a description says what the ability does. The rules below it are read before the match.</summary>
    private static string Effect(string description) => description.Split('\n')[0].Replace("**", "");

    /// <summary>Long descriptions get smaller letters instead of losing their end.</summary>
    private void ShowDescription(string text)
    {
        var font = _description.GetThemeFont("font");
        var size = 44;
        while (size > 26 && Height(size) > _descriptionHeight) size -= 2;
        HudStyle.Sized(_description, size);
        _description.Text = text;

        float Height(int size)
        {
            var height = font.GetMultilineStringSize(text, HorizontalAlignment.Left, TextWidth, size).Y;
            return height + LineSpacing * (height / font.GetHeight(size) - 1);
        }
    }

    private static Button Action(string key, string variation, int fontSize, int weight) => HudStyle.Sized(new Button
    {
        Text = key,
        CustomMinimumSize = new Vector2(0, ButtonHeight),
        ThemeTypeVariation = variation,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsStretchRatio = weight,
        FocusMode = FocusModeEnum.None,
    }, fontSize);
}
