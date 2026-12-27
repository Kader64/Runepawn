using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot.Tests;

/// <summary>Builds the view and the legal actions that GameSession would pass to the bot. The bot always sits on seat 0.</summary>
internal sealed class BoardBuilder(int players = 2)
{
    public static readonly PawnTypeId Plain = new("plain");

    private readonly PawnState[][] _pawns =
        [.. Enumerable.Range(0, players).Select(seat => Enumerable.Range(0, 4).Select(slot => Pawn(players, seat, slot, null, Plain)).ToArray())];
    private readonly List<TrapState> _traps = [];
    private FireState? _fire;

    /// <param name="steps">Tiles from the pawn's own start tile, <c>null</c> for StartBase.</param>
    public BoardBuilder With(int seat, int slot, int? steps, PawnTypeId? type = null, int? poison = null)
    {
        _pawns[seat][slot] = Pawn(players, seat, slot, steps, type ?? Plain, poison);
        return this;
    }

    public BoardBuilder WithStacks(int seat, int slot, int stacks)
    {
        _pawns[seat][slot] = _pawns[seat][slot] with { Stacks = stacks };
        return this;
    }

    public BoardBuilder MovedFrom(int seat, int slot, int steps)
    {
        _pawns[seat][slot] = _pawns[seat][slot] with { StepsBeforeMove = steps };
        return this;
    }

    public BoardBuilder WithEffect(int seat, int slot, StatusEffectId effect, int turns)
    {
        _pawns[seat][slot] = _pawns[seat][slot] with { Effects = [new StatusEffect(effect, turns, new PawnRef(seat == 0 ? 1 : 0, 0))] };
        return this;
    }

    public BoardBuilder WithCooldownAbility(int seat, int slot, int left = 0)
    {
        _pawns[seat][slot] = _pawns[seat][slot] with { AbilityCooldownTurns = 3, AbilityCooldownLeft = left };
        return this;
    }

    public BoardBuilder WithTrap(int slot, int track, int seat = 0)
    {
        _traps.Add(new TrapState(new PawnRef(seat, slot), track));
        return this;
    }

    /// <summary>The only fire on the board, lit by the first pawn of seat 1.</summary>
    public BoardBuilder WithFire(int track)
    {
        _fire = new FireState(new PawnRef(1, 0), track, 3);
        return this;
    }

    public GameView View(TurnPhase phase, int? roll = null) => new(
        0, 0, 1, phase, roll,
        [.. _pawns.Select((pawns, seat) => new SeatState(seat, Commanders.Oracle, 1, pawns))],
        _traps, []) { Fires = _fire is { } fire ? [fire] : [] };

    public static PawnRef Own(int slot) => new(0, slot);

    public static PawnRef Enemy(int slot) => new(1, slot);

    public static LegalAction Simple(GameAction action) => new(action, null, []);

    public static LegalAction Move(int slot, int toSteps, params PawnRef[] captures) =>
        new(new MovePawn(Own(slot)), Location(2, 0, toSteps), captures);

    public static LegalAction Ability(int slot, PawnRef? target = null, int? toSteps = null) =>
        new(new UseAbility(Own(slot), target), toSteps is { } steps ? Location(2, 0, steps) : null, []);

    private static PawnState Pawn(int players, int seat, int slot, int? steps, PawnTypeId type, int? poison = null) => new(
        new PawnRef(seat, slot), type, Location(players, seat, steps), steps, null, false,
        poison is { } turns ? [new StatusEffect(StatusEffects.Poison, turns, new PawnRef(seat == 0 ? 1 : 0, 0))] : []);

    private static PawnLocation Location(int players, int seat, int? steps) => steps switch
    {
        null => new(PawnZone.StartBase, 0),
        Board.HomeSteps => new(PawnZone.Home, 0),
        _ => new(PawnZone.Track, (Board.StartTiles[players][seat] + steps.Value) % Board.TrackLength),
    };
}
