using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>What the effects of one player do, in the place of the cards. Any touch closes it.</summary>
internal sealed partial class EffectSheet(ILocalizer localizer) : ScrollContainer
{
    private const int IconSize = 96;
    /// <summary>For an icon together with a head.</summary>
    private const int IconWidth = 2 * IconSize;

    private readonly VBoxContainer _rows = HudStyle.Spaced(new VBoxContainer(), Spacing.Small);
    private Vector2 _touched;

    public event Action? Closed;

    public override void _Ready()
    {
        HorizontalScrollMode = ScrollMode.Disabled;
        VerticalScrollMode = ScrollMode.ShowNever;
        _rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(_rows);
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click) return;
        if (click.Pressed) _touched = click.Position;
        // A longer way scrolls the list.
        else if (_touched.DistanceTo(click.Position) < Spacing.Parts) Closed?.Invoke();
    }

    /// <param name="pawnName">Name of a pawn on which an effect works.</param>
    public void Show(IReadOnlyList<PlayerEffect> effects, Func<PlayerEffect, string?> pawnName)
    {
        Look.Clear(_rows);
        // The names stand in one line, also next to a head.
        var width = effects.Any(effect => effect.Pawn is not null) ? IconWidth : IconSize;
        foreach (var effect in effects) _rows.AddChild(Row(effect, pawnName(effect), width));
        ScrollVertical = 0;
    }

    private HBoxContainer Row(PlayerEffect effect, string? pawn, int width)
    {
        var row = HudStyle.Spaced(new HBoxContainer(), Spacing.Parts);
        var place = new Control { CustomMinimumSize = new Vector2(width, IconSize), MouseFilter = MouseFilterEnum.Ignore };
        place.AddChild(new EffectIcon(effect with { Turns = null }, IconSize));
        row.AddChild(place);

        var texts = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, -Spacing.Parts);
        texts.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var name = HudStyle.Outlined(HudStyle.Text(TextSize.Button), 14);
        name.AddThemeColorOverride("font_color", UiColors.Amber);
        name.Text = localizer.Translate(NameKey(effect.Id));
        texts.AddChild(name);
        var text = HudStyle.Text(TextSize.Note);
        text.Text = (pawn is null ? "" : pawn + ". ") + localizer.Translate(DescriptionKey(effect.Id));
        text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        texts.AddChild(text);
        row.AddChild(texts);

        var time = HudStyle.Outlined(HudStyle.Text(TextSize.Text, HorizontalAlignment.Right), 12);
        time.Text = effect.Turns is { } turns ? localizer.Translate(Plurals.Key("matchview.effect.turns", turns), turns) : localizer.Translate("matchview.effect.once");
        row.AddChild(time);
        return row;
    }

    public static string NameKey(StatusEffectId effect) => $"matchview.effect.{effect}";
    public static string DescriptionKey(StatusEffectId effect) => $"matchview.effect.{effect}_text";
}
