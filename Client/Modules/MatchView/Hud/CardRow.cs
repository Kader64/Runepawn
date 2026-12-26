using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The viewer's four pawns, on the same cards as in the loadout. The light around a card says what the pawn can do now.</summary>
internal sealed partial class CardRow : HBoxContainer
{
    private readonly Dictionary<PawnRef, PlayingCard> _cards = [];

    public event Action<PawnRef>? PawnPressed;

    public override void _Ready() => HudStyle.Spaced(this, Spacing.Small);

    public PlayingCard Of(PawnRef pawn) => _cards[pawn];

    /// <param name="setOf"><c>null</c> for a pawn until the catalog is loaded.</param>
    public void Update(SeatState seat, TurnInput input, Func<PawnTypeId, PawnSetId?> setOf, Func<PawnTypeId, AbilityKind?> kindOf)
    {
        foreach (var pawn in seat.Pawns)
        {
            if (!_cards.TryGetValue(pawn.Pawn, out var card))
            {
                card = _cards[pawn.Pawn] = new PlayingCard();
                card.Pressed += () => PawnPressed?.Invoke(pawn.Pawn);
                AddChild(card);
            }
            card.Show(pawn, setOf(pawn.Type), kindOf(pawn.Type), LightOf(pawn.Pawn, input));
        }
    }

    private static CardLight LightOf(PawnRef pawn, TurnInput input) =>
        input.UsablePawns.Contains(pawn) ? CardLight.Use
        : !input.MovablePawns.Contains(pawn) ? CardLight.Off
        : input.IsOrdering ? CardLight.Use
        : input.IsLeaving(pawn) ? CardLight.Leave : CardLight.Move;
}
