using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Passive;
using Runepawn.Server.GameRules.BoardObjects;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules;

/// <param name="Steps">Value of <see cref="PawnState.Steps"/> after the move.</param>
/// <param name="BonusSteps">Part of the move that comes from a passive ability.</param>
/// <param name="Capture">Enemy on the destination. A trap there still prevents the capture.</param>
internal sealed record MovePlan(int Steps, int BonusSteps, PawnLocation Destination, PawnRef? Capture);

/// <summary>What a pawn sees: the nearest pawn ahead of it or behind it.</summary>
internal sealed record Sight(int Distance, PawnState Pawn);

/// <summary>
/// Working copy of one action: replaces the immutable state step by step and records the events in the order they happen.
/// </summary>
internal sealed class Play(GameState state, Rulebook rules, Draw? draw = null)
{
    private readonly List<EmittedEvent> _events = [];

    public GameState State { get; set; } = state;
    public IReadOnlyList<EmittedEvent> Events => _events;

    public IEnumerable<PawnState> Pawns => State.Seats.SelectMany(seat => seat.Pawns);
    public PawnState Pawn(PawnRef pawn) => State.Seats[pawn.Seat].Pawns[pawn.Slot];
    public Ability AbilityOf(PawnState pawn) => rules.Abilities[pawn.Type];
    public Status StatusOf(StatusEffect effect) => rules.Statuses[effect.Id];

    public bool CanAct(PawnState pawn) => !pawn.Effects.Any(effect => StatusOf(effect).PreventsActing);

    /// <summary>Only while an action is performed. Listing the legal actions decides nothing by chance.</summary>
    /// <returns>A number from 0 to <paramref name="options"/> - 1.</returns>
    public int Draw(int options) => (draw ?? throw new InvalidOperationException("Nothing can be drawn now."))(options);

    /// <summary>Nothing can capture the pawn.</summary>
    public bool IsShielded(PawnState pawn) => pawn.Effects.Any(effect => StatusOf(effect).PreventsCapture);

    public bool IsImmune(PawnState pawn) => PassivesOf(pawn).Any(passive => passive.GivesImmunity);

    /// <summary>
    /// Of the pawn itself, unless it is stunned, and of its player's commander. In home only an ability of the kind
    /// <see cref="AbilityKind.Home"/> works, and it works nowhere else.
    /// </summary>
    public IEnumerable<PassivePart> PassivesOf(PawnState pawn)
    {
        var isInHome = pawn.Location.Zone == PawnZone.Home;
        var own = CanAct(pawn) && (AbilityOf(pawn).Kind == AbilityKind.Home) == isInHome ? AbilityOf(pawn).Passives : [];
        return isInHome ? own : own.Concat(rules.Commanders[State.Seats[pawn.Pawn.Seat].Commander].Passives);
    }

    /// <summary>Call it before the pawn's own player moves the pawn, see <see cref="PawnState.StepsBeforeMove"/>.</summary>
    public void RememberTile(PawnRef pawn) => Update(Pawn(pawn) with { StepsBeforeMove = Pawn(pawn).Steps });

    /// <summary>The tile that many steps back is free and not before the start tile of the pawn.</summary>
    /// <param name="pawn">Stands on the track.</param>
    public bool CanStepBack(PawnState pawn, int steps) =>
        pawn.Steps >= steps && PawnOnTrack(Locate(pawn.Pawn.Seat, pawn.Steps.Value - steps).Index) is null;

    /// <summary>Only one pawn may stand on a tile.</summary>
    public PawnState? PawnOnTrack(int trackIndex) =>
        Pawns.FirstOrDefault(pawn => pawn.Location == new PawnLocation(PawnZone.Track, trackIndex));

    /// <summary>The place after that many steps. In home it is the first free one, counted from the farthest.</summary>
    public PawnLocation Locate(int seat, int steps) => steps == Board.HomeSteps
        ? new PawnLocation(PawnZone.Home, State.Seats[seat].Pawns.Count(pawn => pawn.Location.Zone == PawnZone.Home))
        : Track.Locate(State.Seats.Count, seat, steps);

    public bool IsStartTile(int trackIndex) => Board.StartTiles[State.Seats.Count].Contains(trackIndex);

    public void Emit(GameEvent gameEvent) => _events.Add(new EmittedEvent(gameEvent));

    public void Update(PawnState pawn) => Update(State.Seats[pawn.Pawn.Seat] with
    {
        Pawns = Replace(State.Seats[pawn.Pawn.Seat].Pawns, pawn.Pawn.Slot, pawn),
    });

    public void Update(SeatState seat) => State = State with { Seats = Replace(State.Seats, seat.Seat, seat) };

    /// <summary>
    /// Puts the pawn on the given step of its own path, without other consequences.
    /// </summary>
    public PawnLocation Place(PawnRef pawn, int steps)
    {
        var location = Locate(pawn.Seat, steps);
        Update(Pawn(pawn) with { Steps = steps, Location = location });
        CountPawnsOnBoard(pawn.Seat);
        return location;
    }

    /// <summary>The count to a guaranteed 6 starts when the last pawn leaves the board, and stops when one enters it.</summary>
    private void CountPawnsOnBoard(int seat)
    {
        var state = State.Seats[seat];
        var isEmpty = state.Pawns.All(pawn => pawn.Location.Zone is PawnZone.StartBase or PawnZone.Home);
        if (isEmpty != state.TurnsToSureSix is null) return;
        Update(state with { TurnsToSureSix = isEmpty ? rules.SureSixAfter(state.Commander) : null });
    }

    /// <summary>As <see cref="Place"/>, and shows the players how the pawn walks there.</summary>
    public void Walk(PawnRef pawn, int steps, int bonusSteps = 0)
    {
        var before = Pawn(pawn);
        var to = Place(pawn, steps);
        Emit(new PawnMoved(pawn, before.Location, to, steps - before.Steps!.Value, bonusSteps));
    }

    /// <summary>Calls the passive parts of every pawn that is on the track or in home when its turn comes.</summary>
    public void ForPassivesOnBoard(Action<PassivePart, PawnState> call)
    {
        foreach (var pawn in Pawns.Select(pawn => pawn.Pawn).ToList())
            foreach (var passive in PassivesOf(Pawn(pawn)))
                if (Pawn(pawn).Location.Zone is PawnZone.Track or PawnZone.Home)
                    call(passive, Pawn(pawn));
    }

    /// <summary>The shorter way between two pawns on the track: positive when <paramref name="to"/> is ahead.</summary>
    public static int Distance(PawnState from, PawnState to) => Track.Distance(from.Location.Index, to.Location.Index);

    /// <summary>Looks forward along the track, up to the first pawn.</summary>
    /// <returns><c>null</c> when nobody stands within the range.</returns>
    public Sight? LookAhead(PawnState viewer, int range) => Look(viewer, range, 1);

    /// <summary>As <see cref="LookAhead"/>, in the other direction.</summary>
    public Sight? LookBehind(PawnState viewer, int range) => Look(viewer, range, -1);

    private Sight? Look(PawnState viewer, int range, int direction)
    {
        for (var distance = 1; distance <= range; distance++)
            if (PawnOnTrack(Track.Offset(viewer.Location.Index, direction * distance)) is { } pawn)
                return new Sight(distance, pawn);
        return null;
    }

    /// <summary>Checks a dice move. Returns <c>null</c> when the pawn cannot make it.</summary>
    public MovePlan? PlanMove(PawnState pawn, int roll)
    {
        if (pawn.Location.Zone == PawnZone.Home || !CanAct(pawn)) return null;

        var leavesBase = pawn.Steps is null;
        if (leavesBase && roll != 6) return null;

        var bonus = pawn.Location.Zone == PawnZone.Track ? PassivesOf(pawn).Sum(passive => passive.BonusSteps(this, pawn)) : 0;
        var target = 0;
        if (pawn.Steps is { } steps)
        {
            // Speed that waited for the pawn does not add up with speed that it already has.
            var waiting = WaitingEffectsOf(pawn).Select(effect => effect.DuringMove).OfType<StatusEffectId>().Except(pawn.Effects.Select(effect => effect.Id));
            var rolled = roll + pawn.Effects.Sum(effect => StatusOf(effect).AddedSteps * effect.Power) + waiting.Sum(status => rules.Statuses[status].AddedSteps);
            // A slowed pawn has nowhere to go after a 1.
            if (rolled + bonus <= 0) return null;
            // Home needs no exact roll: a pawn that would go past it enters it.
            target = Math.Min(Board.HomeSteps, steps + rolled + bonus);
            bonus = Math.Clamp(target - steps - rolled, 0, bonus);
        }

        var destination = Locate(pawn.Pawn.Seat, target);
        // Home has room for all pawns of the player.
        if (destination.Zone == PawnZone.Home || PawnOnTrack(destination.Index) is not { } occupant) return new MovePlan(target, bonus, destination, null);
        return CanCapture(pawn, occupant) ? new MovePlan(target, bonus, destination, occupant.Pawn) : null;
    }

    /// <summary>Effects of the player that the pawn would use up by moving now. Leaving the start base does not count as a move.</summary>
    public IEnumerable<WaitingEffect> WaitingEffectsOf(PawnState pawn) =>
        pawn.Steps is null ? [] : State.Seats[pawn.Pawn.Seat].WaitingEffects.Select(effect => rules.WaitingEffects[effect]);

    private bool CanCapture(PawnState pawn, PawnState occupant) =>
        occupant.Pawn.Seat != pawn.Pawn.Seat
        && !IsShielded(occupant)
        && PassivesOf(pawn).All(passive => passive.AllowsCapturing);

    /// <summary>Sends the pawn back to its start base. It loses its effects, stacks and what it left on the board, gets its ability uses back and its cooldown ends.</summary>
    /// <returns><c>false</c> when a shield saved it.</returns>
    public bool Capture(PawnRef victim, PawnRef capturedBy, CaptureCause cause)
    {
        var pawn = Pawn(victim);
        if (IsShielded(pawn))
        {
            Emit(new CaptureBlocked(victim, capturedBy, cause));
            return false;
        }

        Update(pawn with { Location = Track.StartBase, Steps = null, LeftBaseThisTurn = false, Effects = [], AbilityUsesLeft = pawn.AbilityUses, AbilityCooldownLeft = 0, Stacks = 0, StepsBeforeMove = null });
        CountPawnsOnBoard(victim.Seat);
        if (capturedBy.Seat != victim.Seat) Update(State.Seats[capturedBy.Seat] with { Captures = State.Seats[capturedBy.Seat].Captures + 1 });
        Emit(new PawnCaptured(victim, pawn.Location, capturedBy, cause));
        foreach (var effect in pawn.Effects) Emit(new EffectRemoved(victim, effect.Id, EffectRemovalReason.Captured));
        LeaveObjects(victim);
        ForPassivesOnBoard((passive, other) => passive.OnPawnCaptured(this, other, victim, capturedBy));
        foreach (var passive in PassivesOf(pawn)) passive.OnCaptured(this, pawn);
        return true;
    }

    public void AddStack(PawnRef pawn) => SetStacks(pawn, Pawn(pawn).Stacks + 1);

    public void SetStacks(PawnRef pawn, int stacks)
    {
        Update(Pawn(pawn) with { Stacks = stacks });
        Emit(new StacksChanged(pawn, stacks));
    }

    /// <summary>A tile has room for one thing, so the new one replaces what lies there, whoever left it.</summary>
    public void PutObject(BoardObject thing, PawnRef owner, int trackIndex)
    {
        foreach (var kind in rules.Objects) kind.Remove(this, trackIndex);
        thing.Place(this, owner, trackIndex);
    }

    /// <summary>Lets the things on the board react to a new turn.</summary>
    public void StartTurnOfObjects()
    {
        foreach (var kind in rules.Objects) kind.OnTurnStarted(this);
    }

    /// <summary>Lets the things on the board work on a pawn that has just stopped on a new tile.</summary>
    /// <returns><c>true</c> when the pawn was captured, which ends its move.</returns>
    public bool EnterTile(PawnRef pawn) =>
        rules.Objects.Any(kind => Pawn(pawn) is { Location.Zone: PawnZone.Track } entered && kind.OnPawnEntered(this, entered));

    /// <summary>Something on the tile would capture the pawn if it stopped there.</summary>
    public bool IsTrapped(PawnState pawn, int trackIndex) => rules.Objects.Any(kind => kind.WouldCapture(this, pawn, trackIndex));

    /// <summary>Tells the things on the board that the pawn has left the track for the start base or home.</summary>
    public void LeaveObjects(PawnRef owner)
    {
        foreach (var kind in rules.Objects) kind.OnOwnerLeft(this, owner);
    }

    /// <summary>A pawn has every status at most once. Of two the stronger one stays, and the new one when they are equal.</summary>
    public void AddEffect(PawnRef pawn, StatusEffect effect)
    {
        if (Pawn(pawn).Effects.Any(old => old.Id == effect.Id && Strength(old).CompareTo(Strength(effect)) > 0)) return;

        RemoveEffect(pawn, effect.Id, EffectRemovalReason.Expired);
        var current = Pawn(pawn);
        Update(current with { Effects = [.. current.Effects, effect] });
        Emit(new EffectApplied(pawn, effect));
    }

    /// <summary>The pawn does not have this effect, or it has a weaker one.</summary>
    public bool IsStrongerThanNow(PawnRef pawn, StatusEffect effect) => Pawn(pawn).Effects.All(old => old.Id != effect.Id || Strength(old).CompareTo(Strength(effect)) < 0);

    /// <summary>To compare two effects of the same kind: first by the power, and then the longer one is usually stronger.</summary>
    private (int Power, double Length) Strength(StatusEffect effect)
    {
        var endsOfTurn = effect.TurnsLeft + (effect.FromNextTurn ? 1 : 0) ?? double.PositiveInfinity;
        return (effect.Power, StatusOf(effect).IsStrongerWhenShorter ? -endsOfTurn : endsOfTurn);
    }

    public void EndCooldown(PawnRef pawn) => Update(Pawn(pawn) with { AbilityCooldownLeft = 0 });

    /// <summary>Takes one turn or move from an effect with an end, and ends it after the last one.</summary>
    public void CountDown(PawnRef pawn, StatusEffect effect)
    {
        if (effect.TurnsLeft is not { } left) return;

        var current = Pawn(pawn);
        Update(current with { Effects = [.. current.Effects.Select(e => e.Id == effect.Id ? effect with { TurnsLeft = left - 1 } : e)] });
        Emit(new EffectTicked(pawn, effect.Id, left - 1));
        if (left > 1) return;

        RemoveEffect(pawn, effect.Id, EffectRemovalReason.Expired);
        StatusOf(effect).OnExpired(this, Pawn(pawn), effect);
    }

    public void RemoveEffect(PawnRef pawn, StatusEffectId effect, EffectRemovalReason reason)
    {
        var current = Pawn(pawn);
        if (current.Effects.All(e => e.Id != effect)) return;
        Update(current with { Effects = [.. current.Effects.Where(e => e.Id != effect)] });
        Emit(new EffectRemoved(pawn, effect, reason));
    }

    /// <summary>Waits for the next pawn that the player moves. A second one of the same kind changes nothing.</summary>
    public void AddWaitingEffect(StatusEffectId effect, PawnRef source)
    {
        var seat = State.Seats[source.Seat];
        if (!seat.WaitingEffects.Contains(effect)) Update(seat with { WaitingEffects = [.. seat.WaitingEffects, effect] });
        Emit(new WaitingEffectAdded(source.Seat, effect, source));
    }

    private static IReadOnlyList<T> Replace<T>(IReadOnlyList<T> items, int index, T item)
    {
        var copy = items.ToArray();
        copy[index] = item;
        return copy;
    }
}
