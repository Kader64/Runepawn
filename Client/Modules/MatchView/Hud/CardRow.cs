using Godot;
using Runepawn.Client.Ui;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The player's four pawns and the commander. A card is lit when it can do something now.</summary>
internal sealed partial class CardRow : HBoxContainer
{
    private readonly Dictionary<PawnRef, PortraitCard> _cards = [];
    private readonly PortraitStudio _portraits;
    private readonly ILocalizer _localizer;
    private PortraitCard? _commander;

    public CardRow(PortraitStudio portraits, ILocalizer localizer) => (_portraits, _localizer) = (portraits, localizer);

    public event Action<PawnRef>? PawnPressed;
    public event Action? CommanderPressed;

    public override void _Ready() => HudStyle.Spaced(this, Spacing.Small);

    public PortraitCard? Commander => _commander;
    public PortraitCard Of(PawnRef pawn) => _cards[pawn];

    /// <param name="commanderUses">Uses per match, <c>null</c> when unlimited or not known yet.</param>
    public void Update(GameView view, TurnInput input, int? commanderUses)
    {
        var seat = view.Seats.First(s => s.Seat == view.ViewerSeat);
        foreach (var pawn in seat.Pawns)
        {
            if (!_cards.TryGetValue(pawn.Pawn, out var card))
            {
                card = _cards[pawn.Pawn] = new PortraitCard(_portraits.Pawn(pawn.Type, Palette.Own));
                card.Pressed += () => PawnPressed?.Invoke(pawn.Pawn);
                AddChild(card);
            }
            card.Show(LookOf(pawn, input));
            card.ShowUses(pawn.AbilityUsesLeft, pawn.AbilityUses, pawn.AbilityCooldownTurns is not null, pawn.AbilityCooldownLeft);
        }

        if (_commander is null)
        {
            _commander = new PortraitCard(_portraits.Commander(seat.Commander, Palette.Own), isCommander: true);
            _commander.Pressed += () => CommanderPressed?.Invoke();
            AddChild(_commander);
        }
        var usable = input.CanUseCommander;
        _commander.Disabled = !usable;
        _commander.Show(usable ? CardLook.Ready : CardLook.Off);
        if (usable) _commander.ShowText(_localizer.Translate(input.Reroll is not null ? "matchview.action.reroll" : "matchview.action.order"));
        else _commander.ShowUses(seat.CommanderUsesLeft, commanderUses, seat.CommanderCooldownTurns is not null, seat.CommanderCooldownLeft);
    }

    private static CardLook LookOf(PawnState pawn, TurnInput input)
    {
        if (input.CanUseAbility(pawn.Pawn) || input.MovablePawns.Contains(pawn.Pawn)) return CardLook.Ready;
        var isAway = pawn.Location.Zone is PawnZone.StartBase or PawnZone.Home;
        return isAway || pawn.AbilityUsesLeft == 0 || pawn.AbilityCooldownLeft > 0 ? CardLook.Off : CardLook.Idle;
    }
}
