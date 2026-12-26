using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The place next to the viewer's banner. It has the one thing of the moment: the die, or a button that ends the turn or takes a choice back.</summary>
internal sealed partial class TurnSlot : Control
{
    public const int Width = 328, Height = 176;
    private const int DieRaise = 16;
    private const float TurnScale = 1.18f;

    private readonly Motion _motion = new();

    public SlotDie Die { get; }
    public CardButton Roll { get; } = new() { Name = "Roll", FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop };
    public Button EndTurn { get; } = Action("EndTurn", "matchview.action.end_turn", ThemeVariations.PrimaryButton);
    public Button Cancel { get; } = Action("Cancel", "matchview.card.cancel", "");

    public TurnSlot(Timeline timeline)
    {
        Die = new SlotDie(timeline);
        CustomMinimumSize = new Vector2(Width, Height);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        foreach (var part in new Control[] { Die, Roll, EndTurn, Cancel })
        {
            AddChild(part);
            part.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            part.Visible = false;
        }
        AddChild(_motion);
        (Die.OffsetTop, Die.OffsetBottom) = (-DieRaise, -DieRaise);
    }

    /// <summary>The die waits for the player, whose turn begins.</summary>
    public void Pulse() => _motion.Pulse(Die, TurnScale);

    /// <param name="part">One of the parts, or <c>null</c> when there is nothing to do or to see.</param>
    public void Show(Control? part, bool canRoll = false)
    {
        foreach (var other in new Control[] { Die, EndTurn, Cancel }) other.Visible = other == part;
        Roll.Visible = canRoll && part == Die;
    }

    private static Button Action(string name, string key, string variation) =>
        HudStyle.Sized(new Button { Name = name, Text = key, ThemeTypeVariation = variation, FocusMode = FocusModeEnum.None }, TextSize.Text);
}
