using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities.Active;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules;

/// <summary>Turn flow of a match of 2 to 4 players, every one alone. Moves and captures are in <see cref="Play"/>, everything that characters do in <see cref="Rulebook"/>.</summary>
internal sealed class GameRulesEngine(Rulebook rules) : IGameRules
{
    public RulesOutcome CreateGame(MatchSetup setup)
    {
        if (setup.Seats.Count is < Board.MinPlayers or > Board.MaxPlayers)
            throw new ArgumentException($"A match needs {Board.MinPlayers} to {Board.MaxPlayers} seats, got {setup.Seats.Count}.", nameof(setup));
        if (setup.StartingSeat < 0 || setup.StartingSeat >= setup.Seats.Count)
            throw new ArgumentException($"Unknown starting seat {setup.StartingSeat}.", nameof(setup));

        var seats = setup.Seats.Select((loadout, seat) => CreateSeat(seat, loadout, setup.Seats.Count)).ToArray();
        var state = new GameState(setup.StartingSeat, 1, TurnPhase.BeforeRoll, null, false, seats, [], []) { StartingSeat = setup.StartingSeat };
        return new RulesOutcome(state,
            [new EmittedEvent(new GameStarted(setup.StartingSeat)), new EmittedEvent(new TurnStarted(setup.StartingSeat, state.TurnNumber, state.Round))]);
    }

    public IReadOnlyList<LegalAction> GetLegalActions(GameState state) => GetLegalActions(new Play(state, rules));

    public Result<RulesOutcome> Apply(GameState state, int seat, GameAction action, int? dice, Draw draw)
    {
        if (state.Phase != TurnPhase.Finished && seat != state.ActiveSeat) return Result<RulesOutcome>.Fail(ErrorCode.NotYourTurn);

        var play = new Play(state, rules, draw);
        if (GetLegalActions(play).All(legal => legal.Action != action))
            return Result<RulesOutcome>.Fail(ErrorCode.IllegalAction, $"{action} in phase {state.Phase}");

        // The dice come from the server, not from the player, so a wrong value is a programming error.
        if (action is RollDice or RerollDice ? dice is not (>= 1 and <= 6) : dice is not null)
            throw new ArgumentOutOfRangeException(nameof(dice), dice, $"Wrong dice for {action}.");

        switch (action)
        {
            case RollDice:
                Roll(play, dice!.Value, isReroll: false);
                break;
            case RerollDice:
                Reroll(play, dice!.Value);
                break;
            case MovePawn move:
                Move(play, play.Pawn(move.Pawn));
                break;
            case CurePawn cure:
                foreach (var effect in play.Pawn(cure.Pawn).Effects.Where(effect => play.StatusOf(effect).IsCuredBySix))
                    play.RemoveEffect(cure.Pawn, effect.Id, EffectRemovalReason.Cured);
                FinishTurn(play);
                break;
            case UseAbility use:
                ActivateAbility(play, play.Pawn(use.Pawn), use.Target);
                break;
            case UseCommander order:
                GiveOrder(play, play.Pawn(order.Pawn), order.Target);
                break;
            case EndTurn:
                FinishTurn(play);
                break;
            default:
                throw new ArgumentException($"Unsupported action: {action}", nameof(action));
        }

        PassWhenNothingLeft(play);
        return Result<RulesOutcome>.Ok(new RulesOutcome(play.State, play.Events));
    }

    public GameView GetView(GameState state, int viewerSeat) => new(
        viewerSeat,
        state.ActiveSeat,
        state.TurnNumber,
        state.Phase,
        state.Phase == TurnPhase.ChooseMove ? state.Roll : null,
        state.Seats,
        state.Traps,
        state.FinishedSeats,
        state.RollOnlyFor) { 
        Runes = state.Runes,
        Fires = state.Fires,
        Round = state.Round,
        DoubleMovesFromRound = rules.Rules.DoubleMovesFromRound,
        LastRound = rules.Rules.LastRound(state.Seats.Count),
    };

    private SeatState CreateSeat(int seat, MatchLoadout loadout, int players)
    {
        if (loadout.Pawns.Count != Board.PawnsPerPlayer || loadout.Pawns.DistinctBy(pawn => pawn.Id).Count() != Board.PawnsPerPlayer)
            throw new ArgumentException($"Seat {seat} needs {Board.PawnsPerPlayer} different pawns.");
        if (!rules.Commanders.ContainsKey(loadout.Commander.Id))
            throw new ArgumentException($"Unknown commander: {loadout.Commander.Id}");

        return new SeatState(seat, loadout.Commander.Id, loadout.Commander.Uses,
            [.. loadout.Pawns.Select((pawn, slot) => CreatePawn(new PawnRef(seat, slot), pawn, players))],
            loadout.Commander.CooldownTurns) { TurnsToSureSix = rules.SureSixAfter(loadout.Commander.Id) };
    }

    private PawnState CreatePawn(PawnRef pawn, PawnDefinition definition, int players)
    {
        if (!rules.Abilities.TryGetValue(definition.Id, out var ability))
            throw new ArgumentException($"Unknown pawn type: {definition.Id}");
        // The client shows the definition, so a mismatch would mislead the player.
        if (definition.Ability.Id != ability.Id || definition.Ability.Kind != ability.Kind)
            throw new ArgumentException($"The definition of {definition.Id} does not match the ability {ability.Id} ({ability.Kind}).");

        return new PawnState(pawn, definition.Id, Track.StartBase, null, definition.Ability.Uses, false, [],
            definition.Ability.Uses, definition.Ability.CooldownTurns) { MaxStacks = ability.Passives.Select(passive => passive.MaxStacks(players)).FirstOrDefault(max => max is not null) };
    }

    private List<LegalAction> GetLegalActions(Play play)
    {
        var state = play.State;
        var seat = state.Seats[state.ActiveSeat];
        var actions = new List<LegalAction>();

        switch (state.Phase)
        {
            case TurnPhase.BeforeRoll:
                actions.Add(new LegalAction(new RollDice(), null, []));
                // A roll meant for one pawn cannot be traded for an ability that ends the turn.
                AddActiveParts(actions, play, seat, beforeRoll: state.RollOnlyFor is null);
                break;

            case TurnPhase.ChooseMove:
                var pawns = seat.Pawns.Where(pawn => state.RollOnlyFor is null || pawn.Pawn == state.RollOnlyFor).ToList();
                foreach (var pawn in pawns)
                    if (play.PlanMove(pawn, state.Roll!.Value) is { } plan)
                        actions.Add(new LegalAction(new MovePawn(pawn.Pawn), plan.Destination, Captures(play, WithWaitingStatuses(play, pawn), plan.Destination, plan.Capture is { } victim ? [victim] : [])));
                var canMove = actions.Count > 0;

                if (state.Roll == 6)
                    foreach (var pawn in pawns.Where(pawn => pawn.Effects.Any(effect => play.StatusOf(effect).IsCuredBySix)))
                        actions.Add(new LegalAction(new CurePawn(pawn.Pawn), null, []));

                if (!state.RollIsFinal && rules.Commanders[seat.Commander].CanReroll && IsReady(seat.CommanderUsesLeft, seat.CommanderCooldownLeft))
                    actions.Add(new LegalAction(new RerollDice(), null, []));
                if (!canMove)
                {
                    AddActiveParts(actions, play, seat, beforeRoll: false);
                    actions.Add(new LegalAction(new EndTurn(), null, []));
                }
                break;

            case TurnPhase.AfterMove:
                AddActiveParts(actions, play, seat, beforeRoll: false);
                actions.Add(new LegalAction(new EndTurn(), null, []));
                break;
        }
        return actions;
    }

    private void AddActiveParts(List<LegalAction> actions, Play play, SeatState seat, bool beforeRoll)
    {
        foreach (var pawn in seat.Pawns)
            if (play.AbilityOf(pawn) is { Active: { } active } ability && IsReady(pawn.AbilityUsesLeft, pawn.AbilityCooldownLeft))
                Add(pawn, ability.Kind, active, target => new UseAbility(pawn.Pawn, target));

        if (rules.Commanders[seat.Commander].Order is { } order && IsReady(seat.CommanderUsesLeft, seat.CommanderCooldownLeft))
            foreach (var pawn in seat.Pawns)
                Add(pawn, order.Kind, order.Part, target => new UseCommander(pawn.Pawn, target));

        void Add(PawnState pawn, AbilityKind kind, ActivePart part, Func<PawnRef?, GameAction> action)
        {
            if (kind == AbilityKind.ActiveTurn && !beforeRoll) return;
            if (pawn.Location.Zone is PawnZone.StartBase or PawnZone.Home || pawn.LeftBaseThisTurn || !play.CanAct(pawn)) return;

            foreach (var option in part.GetOptions(play, pawn))
                actions.Add(new LegalAction(action(option.Target), option.Destination, Captures(play, pawn, option.Destination, option.Captures)));
        }
    }

    /// <summary>A pawn that falls into a trap captures nobody.</summary>
    private static IReadOnlyList<PawnRef> Captures(Play play, PawnState pawn, PawnLocation? destination, IReadOnlyList<PawnRef> captures) =>
        destination is { Zone: PawnZone.Track } tile && play.IsTrapped(pawn, tile.Index) ? [] : captures;

    /// <summary>The pawn as it will be when it stops on its new tile.</summary>
    private static PawnState WithWaitingStatuses(Play play, PawnState pawn) =>
        pawn with { Effects = [.. pawn.Effects, .. play.WaitingEffectsOf(pawn).Select(effect => effect.StatusFor(pawn.Pawn)).OfType<StatusEffect>()] };

    private static bool IsReady(int? usesLeft, int cooldownLeft) => usesLeft is null or > 0 && cooldownLeft == 0;

    private void Roll(Play play, int value, bool isReroll)
    {
        UseRollForLeavingBase(play);
        var seat = play.State.Seats[play.State.ActiveSeat];
        // A guaranteed 6 cannot be repeated, so a reroll always follows a roll that was left to chance.
        var isSure = !isReroll && seat.TurnsToSureSix == 0;
        if (isSure)
        {
            value = 6;
            if (rules.Commanders[seat.Commander].SureSixAfterTurns is not null) play.Emit(new CommanderUsed(seat.Seat, seat.Commander));
        }
        else if (!isReroll && seat.TurnsToSureSix is { } turns) play.Update(seat with { TurnsToSureSix = turns - 1 });
        play.State = play.State with { Phase = TurnPhase.ChooseMove, Roll = value, RollIsFinal = isReroll || isSure };
        play.Emit(new DiceRolled(play.State.ActiveSeat, value, isReroll, isSure));
    }

    /// <summary>This is the roll that a pawn got for leaving the start base, so its next move gives no other.</summary>
    private static void UseRollForLeavingBase(Play play)
    {
        foreach (var pawn in play.State.Seats[play.State.ActiveSeat].Pawns)
            if (pawn.LeftBaseThisTurn && pawn.Effects.Any(effect => effect.Id == StatusEffects.ExtraRoll && effect.TurnsLeft is not null))
                play.RemoveEffect(pawn.Pawn, StatusEffects.ExtraRoll, EffectRemovalReason.Expired);
    }

    private void Reroll(Play play, int value)
    {
        var seat = SpendCommander(play);
        play.Emit(new CommanderUsed(seat.Seat, seat.Commander));
        if (value == play.State.Roll) value = DrawOther(play, value);
        Roll(play, value, isReroll: true);
    }

    /// <summary>One of the five other results, each with the same chance.</summary>
    private static int DrawOther(Play play, int value)
    {
        var other = play.Draw(5) + 1;
        return other < value ? other : other + 1;
    }

    private static SeatState SpendCommander(Play play)
    {
        var seat = play.State.Seats[play.State.ActiveSeat];
        play.Update(seat with { CommanderUsesLeft = seat.CommanderUsesLeft - 1, CommanderCooldownLeft = seat.CommanderCooldownTurns ?? 0 });
        return seat;
    }

    private static void Move(Play play, PawnState pawn)
    {
        var plan = play.PlanMove(pawn, play.State.Roll!.Value)!;
        if (pawn.Location.Zone == PawnZone.StartBase)
        {
            play.Place(pawn.Pawn, plan.Steps);
            play.Update(play.Pawn(pawn.Pawn) with { LeftBaseThisTurn = true });
            play.Emit(new PawnLeftBase(pawn.Pawn, plan.Destination));
            CaptureOccupant(play, pawn.Pawn, plan);
            // Shows where the roll comes from. Any pawn may use it.
            play.AddEffect(pawn.Pawn, new StatusEffect(StatusEffects.ExtraRoll, 1, pawn.Pawn));
            GrantExtraRoll(play, onlyFor: null);
            return;
        }

        var wasExtraRollForPawn = play.State.RollOnlyFor is not null;
        CloseRoll(play);
        var waiting = TakeWaitingEffects(play, pawn);
        play.Walk(pawn.Pawn, plan.Steps, plan.BonusSteps);
        foreach (var effect in waiting) effect.Apply(play, pawn.Pawn);

        if (plan.Destination.Zone == PawnZone.Track)
        {
            // The trap works first, so it also protects the pawn standing on it.
            if (play.EnterTile(pawn.Pawn)) return;
            CaptureOccupant(play, pawn.Pawn, plan);
            AfterMove();
            return;
        }

        foreach (var effect in play.Pawn(pawn.Pawn).Effects.Where(effect => play.StatusOf(effect).EndsOnHomeLane))
            play.RemoveEffect(pawn.Pawn, effect.Id, EffectRemovalReason.EnteredHomeLane);
        if (plan.Destination.Zone == PawnZone.Home) ReachHome(play, pawn.Pawn);
        else AfterMove();

        void AfterMove()
        {
            foreach (var passive in play.PassivesOf(play.Pawn(pawn.Pawn))) passive.OnMoved(play, pawn);
            var moved = play.Pawn(pawn.Pawn);
            if (!wasExtraRollForPawn && moved.Effects.Any(effect => play.StatusOf(effect).GivesExtraRoll))
                GrantExtraRoll(play, onlyFor: pawn.Pawn);
        }
    }

    /// <summary>The next move uses up everything that waited for it, whether it helps this pawn or not.</summary>
    private static IReadOnlyList<WaitingEffect> TakeWaitingEffects(Play play, PawnState pawn)
    {
        var seat = play.State.Seats[pawn.Pawn.Seat];
        IReadOnlyList<WaitingEffect> effects = [.. play.WaitingEffectsOf(pawn)];
        foreach (var effect in seat.WaitingEffects) play.Emit(new WaitingEffectUsed(seat.Seat, effect, pawn.Pawn));
        play.Update(seat with { WaitingEffects = [] });
        return effects;
    }

    private static void GrantExtraRoll(Play play, PawnRef? onlyFor)
    {
        play.State = play.State with { Phase = TurnPhase.BeforeRoll, Roll = null, RollIsFinal = false, RollOnlyFor = onlyFor };
        play.Emit(new ExtraRollGranted(play.State.ActiveSeat, onlyFor));
    }

    private static void CaptureOccupant(Play play, PawnRef pawn, MovePlan plan)
    {
        if (plan.Capture is { } victim) play.Capture(victim, pawn, CaptureCause.Move);
    }

    private static void ReachHome(Play play, PawnRef pawn)
    {
        play.Emit(new PawnReachedHome(pawn));
        foreach (var effect in play.Pawn(pawn).Effects) play.RemoveEffect(pawn, effect.Id, EffectRemovalReason.ReachedHome);
        play.LeaveObjects(pawn);
        if (play.State.Seats[pawn.Seat].Pawns.All(p => p.Location.Zone == PawnZone.Home) && FinishPlayer(play, pawn.Seat)) return;

        var home = play.Pawn(pawn);
        foreach (var passive in play.PassivesOf(home)) passive.OnReachedHome(play, home);
    }

    /// <returns><c>true</c> when only one player is left, which settles all places and ends the match.</returns>
    private static bool FinishPlayer(Play play, int seat)
    {
        IReadOnlyList<int> finished = [.. play.State.FinishedSeats, seat];
        play.State = play.State with { FinishedSeats = finished };
        play.Emit(new PlayerFinished(seat, finished.Count));
        if (finished.Count < play.State.Seats.Count - 1) return false;

        EndMatch(play, [.. finished, .. play.State.Seats.Select(other => other.Seat).Except(finished)]);
        return true;
    }

    private static void EndMatch(Play play, IReadOnlyList<int> places) =>
        play.State = play.State with { Phase = TurnPhase.Finished, Roll = null, RollIsFinal = false, RollOnlyFor = null, Places = places };

    /// <summary>
    /// Places after the last round. First those who have finished, then by pawns in home, by tiles left for the others, by
    /// captures, and the later in the order of turns the better, because the first turn is an advantage.
    /// </summary>
    private static IReadOnlyList<int> PlacesByPawns(GameState state) =>
    [
        .. state.FinishedSeats,
        .. state.Seats.Where(seat => !state.FinishedSeats.Contains(seat.Seat))
            .OrderByDescending(seat => seat.Pawns.Count(pawn => pawn.Location.Zone == PawnZone.Home))
            // A pawn in the start base is one tile behind its start tile.
            .ThenBy(seat => seat.Pawns.Sum(pawn => Board.HomeSteps - (pawn.Steps ?? -1)))
            .ThenByDescending(seat => seat.Captures)
            .ThenByDescending(seat => OrderInRound(state, seat.Seat))
            .Select(seat => seat.Seat),
    ];

    private void ActivateAbility(Play play, PawnState pawn, PawnRef? target)
    {
        var ability = play.AbilityOf(pawn);
        play.Update(pawn with { AbilityUsesLeft = pawn.AbilityUsesLeft - 1, AbilityCooldownLeft = pawn.AbilityCooldownTurns ?? 0 });
        play.Emit(new AbilityUsed(pawn.Pawn, ability.Id, target));
        Activate(play, ability.Kind, ability.Active!, pawn.Pawn, target);
    }

    private void GiveOrder(Play play, PawnState pawn, PawnRef? target)
    {
        var seat = SpendCommander(play);
        var order = rules.Commanders[seat.Commander].Order!;
        play.Emit(new CommanderUsed(seat.Seat, seat.Commander, pawn.Pawn, target));
        Activate(play, order.Kind, order.Part, pawn.Pawn, target);
    }

    private void Activate(Play play, AbilityKind kind, ActivePart part, PawnRef pawn, PawnRef? target)
    {
        part.Effect.Apply(play, play.Pawn(pawn), target is { } aim ? play.Pawn(aim) : null);

        if (kind == AbilityKind.ActiveTurn) FinishTurn(play);
        // An ability used after a roll without a move closes the roll, even if it has just made a move possible.
        else if (play.State.Phase == TurnPhase.ChooseMove) CloseRoll(play);
    }

    private void FinishTurn(Play play)
    {
        var seat = play.State.ActiveSeat;
        foreach (var pawn in play.State.Seats[seat].Pawns) TickEffects(play, pawn.Pawn);
        foreach (var pawn in play.State.Seats[seat].Pawns.Where(pawn => pawn.LeftBaseThisTurn))
            play.Update(pawn with { LeftBaseThisTurn = false });
        play.Emit(new TurnEnded(seat));

        var next = NextSeat(play.State);
        var endsRound = OrderInRound(play.State, next) <= OrderInRound(play.State, seat);
        if (endsRound && play.State.Round >= rules.Rules.LastRound(play.State.Seats.Count))
        {
            EndMatch(play, PlacesByPawns(play.State));
            return;
        }

        play.State = play.State with
        {
            ActiveSeat = next,
            Round = play.State.Round + (endsRound ? 1 : 0),
            TurnNumber = play.State.TurnNumber + 1,
            Phase = TurnPhase.BeforeRoll,
            Roll = null,
            RollIsFinal = false,
            RollOnlyFor = null,
        };
        TickCooldowns(play, play.State.ActiveSeat);
        play.Emit(new TurnStarted(play.State.ActiveSeat, play.State.TurnNumber, play.State.Round));
        play.StartTurnOfObjects();
        play.ForPassivesOnBoard((passive, pawn) => passive.MovePawnsAtTurnStart(play, pawn));
        play.ForPassivesOnBoard((passive, pawn) => passive.OnTurnStarted(play, pawn));
    }

    /// <summary>Players who have finished have no more turns.</summary>
    private static int NextSeat(GameState state) => Enumerable.Range(1, state.Seats.Count)
        .Select(i => (state.ActiveSeat + i) % state.Seats.Count)
        .First(seat => !state.FinishedSeats.Contains(seat));

    /// <summary>0 for the seat that began the match. It keeps its place in the order also after it has finished.</summary>
    private static int OrderInRound(GameState state, int seat) => (seat - state.StartingSeat + state.Seats.Count) % state.Seats.Count;

    private static void TickCooldowns(Play play, int seat)
    {
        var state = play.State.Seats[seat];
        play.Update(state with
        {
            CommanderCooldownLeft = Math.Max(0, state.CommanderCooldownLeft - 1),
            Pawns = [.. state.Pawns.Select(pawn => pawn with { AbilityCooldownLeft = Math.Max(0, pawn.AbilityCooldownLeft - 1) })],
        });
    }

    private static void TickEffects(Play play, PawnRef pawn)
    {
        // A shield still protects from what ends in the same turn, so it goes last.
        foreach (var effect in play.Pawn(pawn).Effects.OrderBy(effect => play.StatusOf(effect).PreventsCapture))
        {
            // An earlier effect may have captured the pawn.
            if (!play.Pawn(pawn).Effects.Contains(effect)) return;
            if (effect.TurnsLeft is not { } turns) continue;

            var ticked = effect.FromNextTurn ? effect with { FromNextTurn = false } : effect with { TurnsLeft = turns - 1 };
            var current = play.Pawn(pawn);
            play.Update(current with { Effects = [.. current.Effects.Select(e => e.Id == effect.Id ? ticked : e)] });
            if (effect.FromNextTurn) continue;

            play.Emit(new EffectTicked(pawn, effect.Id, turns - 1));
            if (turns > 1) continue;

            play.RemoveEffect(pawn, effect.Id, EffectRemovalReason.Expired);
            play.StatusOf(effect).OnExpired(play, play.Pawn(pawn), effect);
        }
    }

    /// <summary>Ends the turn when the player could only end it anyway.</summary>
    private void PassWhenNothingLeft(Play play)
    {
        if (play.State.Phase is not (TurnPhase.ChooseMove or TurnPhase.AfterMove)) return;

        var actions = GetLegalActions(play);
        if (actions.All(legal => legal.Action is EndTurn)) FinishTurn(play);
        // The roll is of no use anymore, only ACTIVE abilities and orders are left.
        else if (actions.All(legal => legal.Action is EndTurn or UseAbility or UseCommander))
            CloseRoll(play);
    }

    private static void CloseRoll(Play play) =>
        play.State = play.State with { Phase = TurnPhase.AfterMove, Roll = null, RollIsFinal = false, RollOnlyFor = null };
}
