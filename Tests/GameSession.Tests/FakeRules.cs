using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.GameSession.Tests;

/// <summary>
/// A tiny game in place of GameRules: roll, move one of two pawns, end the turn. A 6 gives an extra roll. A player
/// whose pawn has travelled <see cref="WinSteps"/> finishes. Pawn 3 has an ability that only its owner sees, usable at any time
/// except between the roll and the move.
/// </summary>
internal sealed class FakeRules : IGameRules
{
    public const int WinSteps = 20;
    public static readonly UseAbility Secret = new(new PawnRef(0, 3), null);

    /// <summary>Makes creating a game and every action throw.</summary>
    public bool IsBroken { get; set; }

    /// <summary>All pawns of this seat are home from the start.</summary>
    public int? FinishedSeat { get; set; }

    /// <summary>The match ends after this turn, and the later seats take the better places.</summary>
    public int? LastTurn { get; set; }

    /// <summary>Added to the events of the next move.</summary>
    public List<GameEvent> WithNextMove { get; } = [];

    public RulesOutcome CreateGame(MatchSetup setup)
    {
        if (IsBroken) throw new InvalidOperationException("Broken on purpose.");
        var seats = setup.Seats.Select((loadout, seat) => new SeatState(seat, loadout.Commander.Id, null,
            [.. Enumerable.Range(0, 4).Select(slot => Pawn(new PawnRef(seat, slot), null) with
            {
                Location = new PawnLocation(seat == FinishedSeat ? PawnZone.Home : PawnZone.StartBase, 0),
            })])).ToArray();
        return new RulesOutcome(
            new GameState(setup.StartingSeat, 1, TurnPhase.BeforeRoll, null, false, seats, [], FinishedSeat is { } finished ? [finished] : []),
            [new(new GameStarted(setup.StartingSeat)), new(new TurnStarted(setup.StartingSeat, 1, 1))]);
    }

    public IReadOnlyList<LegalAction> GetLegalActions(GameState state)
    {
        var seat = state.ActiveSeat;
        var ability = new UseAbility(new PawnRef(seat, 3), null);
        GameAction[] actions = state.Phase switch
        {
            TurnPhase.BeforeRoll => [new RollDice(), ability],
            TurnPhase.ChooseMove => [new MovePawn(new PawnRef(seat, 0)), new MovePawn(new PawnRef(seat, 1))],
            TurnPhase.AfterMove => [ability, new EndTurn()],
            _ => [],
        };
        return [.. actions.Select(action => new LegalAction(action, null, []))];
    }

    public Result<RulesOutcome> Apply(GameState state, int seat, GameAction action, int? dice, Draw draw)
    {
        if (IsBroken) throw new InvalidOperationException("Broken on purpose.");
        if (seat != state.ActiveSeat) return Result<RulesOutcome>.Fail(ErrorCode.NotYourTurn);
        if (GetLegalActions(state).All(legal => legal.Action != action)) return Result<RulesOutcome>.Fail(ErrorCode.IllegalAction);
        if (action is RollDice != dice is >= 1 and <= 6) throw new ArgumentOutOfRangeException(nameof(dice));

        return Result<RulesOutcome>.Ok(action switch
        {
            RollDice => new(state with { Phase = TurnPhase.ChooseMove, Roll = dice }, [new(new DiceRolled(seat, dice!.Value, false))]),
            MovePawn move => AddTo(Move(state, move.Pawn)),
            UseAbility use => new(state, [new(new AbilityUsed(use.Pawn, Abilities.PlaceTrap, null), seat)]),
            _ => EndTurn(state),
        });
    }

    private RulesOutcome AddTo(RulesOutcome outcome)
    {
        EmittedEvent[] added = [.. WithNextMove.Select(e => new EmittedEvent(e))];
        WithNextMove.Clear();
        return outcome with { Events = [.. added, .. outcome.Events] };
    }

    private RulesOutcome EndTurn(GameState state)
    {
        var seat = state.ActiveSeat;
        if (state.TurnNumber == LastTurn)
            return new(
                state with { Phase = TurnPhase.Finished, Places = [.. state.FinishedSeats.Union(state.Seats.Select(other => other.Seat).Reverse())] },
                [new(new TurnEnded(seat))]);
        var next = Enumerable.Range(1, state.Seats.Count).Select(step => (seat + step) % state.Seats.Count)
            .First(other => !state.FinishedSeats.Contains(other));
        return new(
            state with { ActiveSeat = next, TurnNumber = state.TurnNumber + 1, Phase = TurnPhase.BeforeRoll },
            [new(new TurnEnded(seat)), new(new TurnStarted(next, state.TurnNumber + 1, state.Round))]);
    }

    public GameView GetView(GameState state, int viewerSeat) =>
        new(viewerSeat, state.ActiveSeat, state.TurnNumber, state.Phase, state.Roll, state.Seats, [], state.FinishedSeats);

    private RulesOutcome Move(GameState state, PawnRef pawn)
    {
        var roll = state.Roll!.Value;
        var steps = (state.Seats[pawn.Seat].Pawns[pawn.Slot].Steps ?? 0) + roll;
        var seats = state.Seats.Select(seat => seat with
        {
            Pawns = [.. seat.Pawns.Select(p => p.Pawn == pawn ? Pawn(pawn, steps) : p)],
        }).ToArray();
        var moved = new EmittedEvent(new PawnMoved(pawn, default, default, roll, 0));
        state = state with { Seats = seats, Roll = null, Phase = TurnPhase.AfterMove };

        if (steps >= WinSteps)
        {
            state = state with { FinishedSeats = [.. state.FinishedSeats, pawn.Seat] };
            var finished = new EmittedEvent(new PlayerFinished(pawn.Seat, state.FinishedSeats.Count));
            if (state.FinishedSeats.Count >= state.Seats.Count - 1) return new(state with { Phase = TurnPhase.Finished }, [moved, finished]);
            var (after, events) = (EndTurn(state).State, EndTurn(state).Events);
            return new(after, [moved, finished, .. events]);
        }
        return roll == 6
            ? new(state with { Phase = TurnPhase.BeforeRoll }, [moved, new(new ExtraRollGranted(pawn.Seat))])
            : new(state, [moved]);
    }

    private static PawnState Pawn(PawnRef pawn, int? steps) =>
        new(pawn, PawnTypes.Wolf, default, steps, null, false, []);
}

/// <summary>Takes the last legal action, so it differs from what the server does for an absent player.</summary>
internal sealed class FakeBot : IBotPlayer
{
    /// <summary>Replaces the normal choice.</summary>
    public Func<GameView, IReadOnlyList<LegalAction>, GameAction>? OnChoose { get; set; }

    public int Decisions { get; private set; }

    public GameAction ChooseAction(GameView view, IReadOnlyList<LegalAction> legalActions)
    {
        Decisions++;
        if (OnChoose is not null) return OnChoose(view, legalActions);
        return legalActions.Select(legal => legal.Action).Last(action => action is not UseAbility);
    }
}
