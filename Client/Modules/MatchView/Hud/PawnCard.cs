using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What a pawn can do, with buttons for its legal actions. It takes the place of the cards while a pawn is selected.</summary>
internal sealed partial class PawnCard : HBoxContainer
{
    private const int CardWidth = 240;
    private const int TextWidth = Spacing.ScreenContent - CardWidth - Spacing.Parts;
    /// <summary>What the name of the ability always leaves for the kind and the state of the pawn.</summary>
    private const int NameWidth = 420;
    private const int LineSpacing = -8;
    private const int ButtonHeight = Spacing.WindowButton;
    private const int SmallestText = 26;

    private readonly ILocalizer _localizer;
    private readonly Func<string, string> _translate;

    private readonly Control _picture = new() { CustomMinimumSize = new Vector2(CardWidth, 0), MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _title = HudStyle.Outlined(HudStyle.Text(TextSize.Strong), 16);
    private readonly Label _details = HudStyle.Text(TextSize.Note, HorizontalAlignment.Right);
    private readonly Label _description = HudStyle.Text(TextSize.Text);
    private readonly Button _use = Action("matchview.card.use", ThemeVariations.PrimaryButton);
    private readonly Button _move = Action("matchview.card.move", ThemeVariations.PrimaryButton);
    private readonly Button _cure = Action("matchview.card.cure", ThemeVariations.PrimaryButton);
    private readonly Button _close = Action("matchview.card.back", "");
    private UseMarks? _uses;
    private (PawnTypeId, PawnSetId?)? _shown;

    public PawnCard(ILocalizer localizer, Func<string, string> translate) => (_localizer, _translate) = (localizer, translate);

    public event Action? UsePressed;
    public event Action? MovePressed;
    public event Action? CurePressed;
    public event Action? ClosePressed;

    public override void _Ready()
    {
        HudStyle.Spaced(this, Spacing.Parts);
        AddChild(_picture);
        var column = HudStyle.Spaced(new VBoxContainer(), Spacing.Small);
        column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(column);

        var top = HudStyle.Spaced(new HBoxContainer(), Spacing.Label);
        column.AddChild(top);
        _title.AddThemeColorOverride("font_color", UiColors.Amber);
        top.AddChild(_title);
        _details.AddThemeColorOverride("font_color", UiColors.Coral);
        _details.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _details.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        top.AddChild(_details);

        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _description.SizeFlagsVertical = SizeFlags.ExpandFill;
        _description.ClipText = true;
        _description.CustomMinimumSize = new Vector2(TextWidth, 0);
        _description.AddThemeConstantOverride("line_spacing", LineSpacing);
        // Taller screens give the description more room, so its letters can be larger.
        _description.Resized += FitDescription;
        column.AddChild(_description);

        var buttons = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        column.AddChild(buttons);
        foreach (var button in new[] { _use, _move, _cure, _close }) buttons.AddChild(button);
        _use.Pressed += () => UsePressed?.Invoke();
        _move.Pressed += () => MovePressed?.Invoke();
        _cure.Pressed += () => CurePressed?.Invoke();
        _close.Pressed += () => ClosePressed?.Invoke();
    }

    public bool CanUse => _use.Visible;

    /// <param name="definition"><c>null</c> until the catalog is loaded.</param>
    public void Update(PawnState pawn, PawnSetId? set, PawnDefinition? definition, TurnInput input)
    {
        ShowPicture(pawn, set, definition?.Ability.Kind);
        _title.Text = _translate(definition?.Ability.NameKey ?? CatalogTexts.PawnName(pawn.Type));
        Look.Fit(_title, TextSize.Strong, NameWidth);

        var details = new List<string>();
        if (definition is not null) details.Add(_localizer.Translate("matchview.kind." + definition.Ability.Kind));
        if (pawn.AbilityCooldownLeft > 0) details.Add(_localizer.Translate("matchview.card.cooldown", pawn.AbilityCooldownLeft));
        if (pawn.Stacks > 0 && pawn.Location.Zone != PawnZone.Home) details.Add(_localizer.Translate("matchview.card.stacks", pawn.MaxStacks is { } max ? $"{pawn.Stacks}/{max}" : pawn.Stacks));
        foreach (var effect in pawn.Effects)
        {
            var turns = effect.TurnsLeft?.ToString() ?? EffectCounter.EndlessSign;
            details.Add(_localizer.Translate($"matchview.card.{effect.Id}", effect.Power > 1 ? $"{turns} ({EffectCounter.PowerSign}{effect.Power})" : turns));
        }
        _details.Text = string.Join(" · ", details);

        _description.Text = definition is null ? "" : Effect(_translate(definition.Ability.DescriptionKey));
        FitDescription();

        _use.Visible = input.CanUseSelected;
        _move.Visible = input.SelectedMove is not null;
        _cure.Visible = input.SelectedCure is not null;
    }

    /// <summary>The same card as in the row, with the uses in the place of the name.</summary>
    private void ShowPicture(PawnState pawn, PawnSetId? set, AbilityKind? kind)
    {
        if (_shown != (pawn.Type, set))
        {
            _shown = (pawn.Type, set);
            Look.Clear(_picture);
            _picture.AddChild(CharacterCard.ForPlay(pawn.Type, set, CardWidth));
            _uses = new UseMarks(TextSize.Text) { GrowVertical = GrowDirection.Both };
            _picture.AddChild(_uses);
            _uses.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            _uses.OffsetTop = _uses.OffsetBottom = CharacterCard.HeightFor(CardWidth) * PlayingCard.FooterMiddle;
        }
        _uses!.Show(pawn.AbilityUsesLeft, pawn.AbilityUses, pawn.AbilityCooldownTurns is not null, pawn.AbilityCooldownLeft, kind == AbilityKind.Home);
    }

    /// <summary>The first line of a description says what the ability does. The rules below it are read before the match.</summary>
    private static string Effect(string description) => description.Split('\n')[0].Replace("**", "");

    /// <summary>Long descriptions get smaller letters instead of losing their end.</summary>
    private void FitDescription()
    {
        if (_description.Size.Y <= 0) return;
        var font = _description.GetThemeFont("font");
        var size = TextSize.Text;
        while (size > SmallestText && Height(size) > _description.Size.Y) size -= 2;
        HudStyle.Sized(_description, size);

        float Height(int size)
        {
            var height = font.GetMultilineStringSize(_description.Text, HorizontalAlignment.Left, TextWidth, size).Y;
            return height + LineSpacing * (height / font.GetHeight(size) - 1);
        }
    }

    private static Button Action(string key, string variation) => HudStyle.Sized(new Button
    {
        Text = key,
        CustomMinimumSize = new Vector2(0, ButtonHeight),
        ThemeTypeVariation = variation,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        FocusMode = FocusModeEnum.None,
    }, TextSize.Button);
}
