using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Turns taps into one of the legal actions sent by the server. A method returns the chosen action,
/// or <c>null</c> when the tap only changed the selection.
/// </summary>
internal sealed class TurnInput
{
    private GameView? _view;

    public IReadOnlyList<LegalAction> LegalActions { get; private set; } = [];

    public int? ActiveSeat => _view?.ActiveSeat;

    /// <summary>The pawn whose card is open. It may belong to either player.</summary>
    public PawnRef? Selected { get; private set; }

    /// <summary>The player pressed Use and now chooses a target.</summary>
    public bool IsTargeting { get; private set; }

    public GameAction? Roll => Find<RollDice>();
    public GameAction? Reroll => Find<RerollDice>();
    public GameAction? EndTurn => Find<EndTurn>();
    public GameAction? SelectedMove => ForSelected<MovePawn>(a => a.Pawn).FirstOrDefault();
    public GameAction? SelectedCure => ForSelected<CurePawn>(a => a.Pawn).FirstOrDefault();
    public bool CanUseSelected => ForSelected<UseAbility>(a => a.Pawn).Any();

    /// <summary>Pawns that can move or be cured now.</summary>
    public IReadOnlyList<PawnRef> MovablePawns =>
        IsTargeting ? [] : [.. LegalActions.Select(a => a.Action switch
        {
            MovePawn move => move.Pawn,
            CurePawn cure => cure.Pawn,
            _ => (PawnRef?)null,
        }).OfType<PawnRef>().Distinct()];

    /// <summary>Moves shown on the board: of the selected pawn, or of all pawns.</summary>
    public IReadOnlyList<LegalAction> VisibleMoves =>
        IsTargeting ? [] : [.. LegalActions.Where(a => a.Action is MovePawn move && (SelectedMove is null || move.Pawn == Selected))];

    public IReadOnlyList<PawnRef> Targets => IsTargeting
        ? [.. ForSelected<UseAbility>(a => a.Pawn).Select(a => a.Target).OfType<PawnRef>()]
        : [];

    public void Update(GameView view, IReadOnlyList<LegalAction> legalActions)
    {
        var isNewDecision = LegalActions.Count == 0 && legalActions.Count > 0;
        (_view, LegalActions) = (view, legalActions);
        // A card left open since the opponent's turn must not hide the roll button.
        if (isNewDecision && !LegalActions.Any(a => ActingPawn(a.Action) == Selected)) ClearSelection();
        IsTargeting = IsTargeting && Targets.Count > 0;
    }

    public bool CanUseAbility(PawnRef pawn) => LegalActions.Any(a => a.Action is UseAbility use && use.Pawn == pawn);

    public GameAction? TapPawn(PawnRef pawn)
    {
        if (IsTargeting)
        {
            var use = ForSelected<UseAbility>(a => a.Pawn).FirstOrDefault(a => a.Target == pawn);
            if (use is not null) ClearSelection();
            return use;
        }

        var own = LegalActions.Where(a => ActingPawn(a.Action) == pawn).ToList();
        if (own is [{ Action: MovePawn onlyMove }]) return Choose(onlyMove);

        // Tapping an enemy that would be captured means the capture, when only one pawn can do it.
        if (own.Count == 0 && Capturing(pawn) is { } capture) return Choose(capture);

        Selected = Selected == pawn ? null : pawn;
        return null;
    }

    /// <summary>A tap on an empty tile: chooses the only move that ends there.</summary>
    public GameAction? TapTile(PawnLocation location)
    {
        var moves = VisibleMoves.Where(a => a.Destination == location).ToList();
        return moves is [var only] ? Choose(only.Action) : null;
    }

    /// <summary>The Use button on the pawn's card.</summary>
    public GameAction? UseSelected()
    {
        var uses = ForSelected<UseAbility>(a => a.Pawn).ToList();
        if (uses.Count == 0) return null;
        if (uses.FirstOrDefault(a => a.Target is null) is { } withoutTarget) return Choose(withoutTarget);
        IsTargeting = true;
        return null;
    }

    /// <summary>Opens the card of a pawn without choosing a move, e.g. from the ability bar.</summary>
    public void Select(PawnRef pawn) => (Selected, IsTargeting) = (pawn, false);

    public void ClearSelection() => (Selected, IsTargeting) = (null, false);

    private GameAction? Capturing(PawnRef enemy)
    {
        if (_view is null || enemy.Seat == _view.ViewerSeat) return null;
        var moves = VisibleMoves.Where(a => a.Captures.Contains(enemy)).ToList();
        return moves is [var only] ? only.Action : null;
    }

    private GameAction Choose(GameAction action)
    {
        ClearSelection();
        return action;
    }

    private GameAction? Find<T>() where T : GameAction => LegalActions.Select(a => a.Action).OfType<T>().FirstOrDefault();

    private IEnumerable<T> ForSelected<T>(Func<T, PawnRef> pawn) where T : GameAction =>
        LegalActions.Select(a => a.Action).OfType<T>().Where(a => pawn(a) == Selected);

    private static PawnRef? ActingPawn(GameAction action) => action switch
    {
        MovePawn move => move.Pawn,
        CurePawn cure => cure.Pawn,
        UseAbility use => use.Pawn,
        _ => null,
    };
}
