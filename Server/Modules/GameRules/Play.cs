using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Server.GameRules.Abilities;
using Runepawn.Server.GameRules.Abilities.Passive;
using Runepawn.Server.GameRules.Statuses;

namespace Runepawn.Server.GameRules;

/// <param name="Steps">Value of <see cref="PawnState.Steps"/> after the move.</param>
/// <param name="BonusSteps">Part of the move that comes from a passive ability.</param>
/// <param name="Capture">Enemy on the destination. A hidden trap can still prevent the capture.</param>
internal sealed record MovePlan(int Steps, int BonusSteps, PawnLocation Destination, PawnRef? Capture);

/// <summary>What a pawn sees: the nearest pawn ahead of it.</summary>
internal sealed record Sight(int Distance, PawnState Pawn);

/// <summary>
/// Working copy of one action: replaces the immutable state step by step and records the events in the order they happen.
/// </summary>
internal sealed class Play(GameState state, Rulebook rules)
{
    private readonly List<EmittedEvent> _events = [];

    public GameState State { get; set; } = state;
    public IReadOnlyList<EmittedEvent> Events => _events;

    public IEnumerable<PawnState> Pawns => State.Seats.SelectMany(seat => seat.Pawns);
    public PawnState Pawn(PawnRef pawn) => State.Seats[pawn.Seat].Pawns[pawn.Slot];
    public Ability AbilityOf(PawnState pawn) => rules.Abilities[pawn.Type];
    public Status StatusOf(StatusEffect effect) => rules.Statuses[effect.Id];

    public bool CanAct(PawnState pawn) => !pawn.Effects.Any(effect => StatusOf(effect).PreventsActing);

    public bool IsImmune(PawnState pawn) => PassivesOf(pawn).Any(passive => passive.GivesImmunity);

    /// <summary>Of the pawn itself and of its player's commander.</summary>
    public IEnumerable<PassivePart> PassivesOf(PawnState pawn) =>
        AbilityOf(pawn).Passives.Concat(rules.Commanders[State.Seats[pawn.Pawn.Seat].Commander].Passives);

    /// <summary>Only one pawn may stand on a tile.</summary>
    public PawnState? PawnOnTrack(int trackIndex) =>
        Pawns.FirstOrDefault(pawn => pawn.Location == new PawnLocation(PawnZone.Track, trackIndex));

    /// <param name="onlyVisibleToSeat">Set for events that would reveal a hidden trap.</param>
    public void Emit(GameEvent gameEvent, int? onlyVisibleToSeat = null) => _events.Add(new EmittedEvent(gameEvent, onlyVisibleToSeat));

    public void Update(PawnState pawn) => Update(State.Seats[pawn.Pawn.Seat] with
    {
        Pawns = Replace(State.Seats[pawn.Pawn.Seat].Pawns, pawn.Pawn.Slot, pawn),
    });

    public void Update(SeatState seat) => State = State with { Seats = Replace(State.Seats, seat.Seat, seat) };

    /// <summary>
    /// Puts the pawn on the given step of its own path. Ends the statuses that a move ends, without other consequences.
    /// </summary>
    public PawnLocation Place(PawnRef pawn, int steps)
    {
        var location = Track.Locate(pawn.Seat, steps);
        Update(Pawn(pawn) with { Steps = steps, Location = location });
        foreach (var effect in Pawn(pawn).Effects.Where(effect => StatusOf(effect).EndsOnMove))
            RemoveEffect(pawn, effect.Id, EffectRemovalReason.Escaped);
        return location;
    }

    /// <summary>As <see cref="Place"/>, and shows the players how the pawn walks there.</summary>
    public void Walk(PawnRef pawn, int steps, int bonusSteps = 0)
    {
        var before = Pawn(pawn);
        var to = Place(pawn, steps);
        Emit(new PawnMoved(pawn, before.Location, to, steps - before.Steps!.Value, bonusSteps));
    }

    /// <summary>Calls the passive parts of every pawn that is on the track when its turn comes.</summary>
    public void ForPassivesOnTrack(Action<PassivePart, PawnState> call)
    {
        foreach (var pawn in Pawns.Select(pawn => pawn.Pawn).ToList())
            foreach (var passive in PassivesOf(Pawn(pawn)))
                if (Pawn(pawn).Location.Zone == PawnZone.Track)
                    call(passive, Pawn(pawn));
    }

    /// <summary>Looks forward along the track, up to the first pawn.</summary>
    /// <returns><c>null</c> when nobody stands within the range.</returns>
    public Sight? LookAhead(PawnState viewer, int range)
    {
        for (var distance = 1; distance <= range; distance++)
            if (PawnOnTrack(Track.Offset(viewer.Location.Index, distance)) is { } pawn)
                return new Sight(distance, pawn);
        return null;
    }

    /// <summary>Checks a dice move. Returns <c>null</c> when the pawn cannot make it.</summary>
    public MovePlan? PlanMove(PawnState pawn, int roll)
    {
        if (pawn.Location.Zone == PawnZone.Home || !CanAct(pawn)) return null;

        var leavesBase = pawn.Steps is null;
        if (leavesBase && roll != 6) return null;

        // The bonus is not optional: a pawn that would overshoot home because of it cannot move.
        var bonus = pawn.Location.Zone == PawnZone.Track ? PassivesOf(pawn).Sum(passive => passive.BonusSteps(this, pawn)) : 0;
        var target = pawn.Steps is { } steps ? steps + roll + bonus : 0;
        if (target > Board.HomeSteps) return null;

        var destination = Track.Locate(pawn.Pawn.Seat, target);
        if (OccupantFor(pawn.Pawn.Seat, destination) is not { } occupant) return new MovePlan(target, bonus, destination, null);
        return CanCapture(pawn, occupant, leavesBase) ? new MovePlan(target, bonus, destination, occupant.Pawn) : null;
    }

    /// <summary>The pawn that takes the only place on the tile. Home has room for everyone.</summary>
    private PawnState? OccupantFor(int seat, PawnLocation tile) => tile.Zone switch
    {
        PawnZone.Track => PawnOnTrack(tile.Index),
        PawnZone.HomeLane => State.Seats[seat].Pawns.FirstOrDefault(pawn => pawn.Location == tile),
        _ => null,
    };

    private bool CanCapture(PawnState pawn, PawnState occupant, bool leavesBase) =>
        occupant.Pawn.Seat != pawn.Pawn.Seat
        && PassivesOf(pawn).All(passive => passive.AllowsCapturing)
        && (leavesBase || !Track.IsStartTile(occupant.Location.Index));

    /// <summary>Sends the pawn back to its start base. It loses its effects, traps and stacks and gets its ability uses back.</summary>
    public void Capture(PawnRef victim, PawnRef capturedBy, CaptureCause cause)
    {
        var pawn = Pawn(victim);
        Update(pawn with { Location = Track.StartBase, Steps = null, LeftBaseThisTurn = false, Effects = [], AbilityUsesLeft = pawn.AbilityUses, Stacks = 0 });
        Emit(new PawnCaptured(victim, pawn.Location, capturedBy, cause));
        foreach (var effect in pawn.Effects) Emit(new EffectRemoved(victim, effect.Id, EffectRemovalReason.Captured));
        RemoveTraps(victim);
        ForPassivesOnTrack((passive, other) => passive.OnPawnCaptured(this, other, victim));
    }

    public void AddStack(PawnRef pawn)
    {
        var stacks = Pawn(pawn).Stacks + 1;
        Update(Pawn(pawn) with { Stacks = stacks });
        Emit(new StacksChanged(pawn, stacks));
    }

    /// <summary>Triggers an enemy trap on the tile the pawn has just entered. Returns <c>true</c> when the pawn was captured.</summary>
    public bool TriggerTrap(PawnRef victim)
    {
        var pawn = Pawn(victim);
        // An immune pawn leaves the trap hidden, so nothing may be announced here.
        if (pawn.Location.Zone != PawnZone.Track || IsImmune(pawn)) return false;

        var trap = State.Traps.FirstOrDefault(t => t.TrackIndex == pawn.Location.Index && t.Owner.Seat != victim.Seat);
        if (trap is null) return false;

        State = State with { Traps = [.. State.Traps.Where(t => t != trap)] };
        var owner = Pawn(trap.Owner);
        Update(owner with { AbilityUsesLeft = owner.AbilityUsesLeft + 1 });
        Emit(new TrapTriggered(trap.Owner, trap.TrackIndex, victim));
        Capture(victim, trap.Owner, CaptureCause.Trap);
        return true;
    }

    public void RemoveTraps(PawnRef owner)
    {
        foreach (var trap in State.Traps.Where(t => t.Owner == owner)) Emit(new TrapRemoved(owner, trap.TrackIndex), owner.Seat);
        State = State with { Traps = [.. State.Traps.Where(t => t.Owner != owner)] };
    }

    public void AddEffect(PawnRef pawn, StatusEffect effect)
    {
        var current = Pawn(pawn);
        Update(current with { Effects = [.. current.Effects, effect] });
        Emit(new EffectApplied(pawn, effect));
    }

    public void RemoveEffect(PawnRef pawn, StatusEffectId effect, EffectRemovalReason reason)
    {
        var current = Pawn(pawn);
        if (current.Effects.All(e => e.Id != effect)) return;
        Update(current with { Effects = [.. current.Effects.Where(e => e.Id != effect)] });
        Emit(new EffectRemoved(pawn, effect, reason));
    }

    private static IReadOnlyList<T> Replace<T>(IReadOnlyList<T> items, int index, T item)
    {
        var copy = items.ToArray();
        copy[index] = item;
        return copy;
    }
}
