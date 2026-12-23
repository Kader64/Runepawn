using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The player's four pawns. A button lights up when the pawn's ability can be used now; any button opens the pawn's card.</summary>
internal sealed partial class AbilityBar : HBoxContainer
{
    private readonly Dictionary<PawnRef, PortraitButton> _buttons = [];
    private readonly PortraitStudio _portraits;
    private readonly Func<string, string> _translate;

    public AbilityBar(PortraitStudio portraits, Func<string, string> translate) => (_portraits, _translate) = (portraits, translate);

    public event Action<PawnRef>? Pressed;

    public override void _Ready() => HudStyle.Spaced(this, 14);

    public bool IsLit(PawnRef pawn) => _buttons[pawn].IsLit;

    public void Update(GameView view, TurnInput input)
    {
        foreach (var pawn in view.Seats.First(s => s.Seat == view.ViewerSeat).Pawns)
        {
            if (!_buttons.TryGetValue(pawn.Pawn, out var button)) button = _buttons[pawn.Pawn] = Create(pawn);
            var usable = input.CanUseAbility(pawn.Pawn);
            button.Show(usable, isDim: !usable && (pawn.AbilityUsesLeft is not null || pawn.AbilityCooldownLeft > 0), pawn.AbilityUsesLeft);
        }
    }

    private PortraitButton Create(PawnState pawn)
    {
        var button = new PortraitButton(_portraits.Pawn(pawn.Type, own: true), _translate(CatalogTexts.PawnName(pawn.Type)));
        button.Pressed += () => Pressed?.Invoke(pawn.Pawn);
        AddChild(button);
        return button;
    }
}
