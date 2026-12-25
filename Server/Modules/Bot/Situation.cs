using System.Collections.Immutable;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>
/// The bot's working copy of what it sees. It changes the copy according to the preview of an action and compares the scores.
/// The chances are estimates of how a player would judge the board, not game rules.
/// </summary>
internal sealed class Situation
{
    public const int DiceSides = 6;

    private readonly BotWeights _weights;
    private readonly Playbook _playbook;
    private readonly int _seat;
    private readonly int _players;
    private readonly Dictionary<PawnRef, BotPawn> _pawns;
    private readonly List<TrapState> _traps;
    private readonly List<RuneState> _runes;
    private readonly List<FireState> _fires;
    private readonly int _runeShieldTurns;
    private double _worth;
    private readonly bool _ownMoveAhead;

    public Situation(GameView view, BotWeights weights, Playbook playbook)
    {
        _runeShieldTurns = playbook.RuneShieldTurns;
        _runes = [.. view.Runes];
        _fires = [.. view.Fires];
        (_weights, _playbook, _seat, _players) = (weights, playbook, view.ViewerSeat, view.Seats.Count);
        _ownMoveAhead = view.Phase == TurnPhase.BeforeRoll;
        TilesPerDot = view.Round >= view.DoubleMovesFromRound ? 2 : 1;
        var startTiles = Board.StartTiles[_players];
        _traps = [.. view.Traps];
        _pawns = view.Seats.SelectMany(seat => seat.Pawns).ToDictionary(
            pawn => pawn.Pawn,
            pawn => new BotPawn(pawn.Pawn, startTiles[pawn.Pawn.Seat], playbook.Of(pawn.Type), pawn.Steps, pawn.Stacks,
                pawn is { AbilityUsesLeft: null or > 0, AbilityCooldownLeft: 0 },
                pawn is { AbilityUses: null, AbilityCooldownTurns: not null },
                pawn.Effects.ToImmutableDictionary(effect => effect.Id, effect => effect.TurnsLeft + (effect.FromNextTurn ? 1 : 0) ?? BotPawn.Endless)));
    }

    /// <summary>Tiles for each dot of the die: 2 once double moves have started.</summary>
    public int TilesPerDot { get; }

    public BotPawn this[PawnRef pawn] => _pawns[pawn];

    public IReadOnlyList<TrapState> Traps => _traps;

    public bool IsOwn(BotPawn pawn) => pawn.Ref.Seat == _seat;

    public IEnumerable<BotPawn> EnemiesOf(BotPawn pawn) => _pawns.Values.Where(other => other.Ref.Seat != pawn.Ref.Seat);

    public IEnumerable<BotPawn> AlliesOf(BotPawn pawn) => _pawns.Values.Where(other => other.Ref.Seat == pawn.Ref.Seat && other.Ref != pawn.Ref);

    public BotPawn? PawnOn(int tile) => _pawns.Values.FirstOrDefault(pawn => pawn.IsOnTrack && pawn.Tile == tile);

    /// <summary>A trap or a fire would capture the pawn on this tile.</summary>
    public bool IsTrapped(BotPawn pawn, int tile) => !pawn.Traits.IsImmune
        && (_traps.Any(trap => trap.TrackIndex == tile && trap.Owner.Seat != pawn.Ref.Seat)
            || _fires.Any(fire => fire.TrackIndex == tile && fire.Owner.Seat != pawn.Ref.Seat));

    /// <summary>The bot is finishing its turn, whose end already counts for the stun of its own pawns.</summary>
    public bool CanActNextTurn(BotPawn pawn) => (pawn.TurnsOf(StatusEffects.Stunned) ?? 0) <= (IsOwn(pawn) ? 1 : 0);

    /// <summary>Nothing can capture the pawn before the next turn of its owner. The end of the bot's own turn already counts.</summary>
    private bool IsShielded(BotPawn pawn) => (pawn.TurnsOf(StatusEffects.Shield) ?? 0) > (IsOwn(pawn) ? 1 : 0);

    /// <summary>Turns in which the owner can still move the pawn while a status lasts. The bot after its move has already used the current one.</summary>
    public int TurnsAhead(BotPawn pawn, int turnsLeft) => IsOwn(pawn) && !_ownMoveAhead ? turnsLeft - 1 : turnsLeft;

    /// <summary>Something good for the bot that the board does not show.</summary>
    public void AddWorth(double worth) => _worth += worth;

    /// <param name="destination"><c>null</c> when the pawn stays where it is.</param>
    public void Move(PawnRef pawn, PawnLocation? destination)
    {
        if (destination is not { } location) return;
        SetSteps(pawn, _pawns[pawn].StepsAt(location));
        EnterTile(pawn);
    }

    /// <summary>The tile that many steps back is free and on the path of the pawn.</summary>
    public bool CanMoveBack(PawnRef pawn, int steps) => _pawns[pawn] is { IsOnTrack: true, Steps: { } from } moved && from >= steps && PawnOn(moved.TileAt(from - steps)) is null;

    public void MoveBack(PawnRef pawn, int steps)
    {
        SetSteps(pawn, _pawns[pawn].Steps - steps);
        EnterTile(pawn);
    }

    public void Swap(PawnRef first, PawnRef second)
    {
        var (a, b) = (_pawns[first].Steps, _pawns[second].Steps);
        SetSteps(first, b);
        SetSteps(second, a);
        EnterTile(first);
        EnterTile(second);
    }

    public void Capture(PawnRef pawn)
    {
        _pawns[pawn] = _pawns[pawn] with { Steps = null, Stacks = 0, Effects = ImmutableDictionary<StatusEffectId, int>.Empty };
        _traps.RemoveAll(trap => trap.Owner == pawn);
        _runes.RemoveAll(rune => rune.Owner == pawn);
        _fires.RemoveAll(fire => fire.Owner == pawn);
        foreach (var other in _pawns.Values.Where(other => other.IsOnBoard && !other.Effects.ContainsKey(StatusEffects.Stunned) && other.Traits.CollectsStacks is not null && !HasFullCollection(other)).ToList())
            _pawns[other.Ref] = other.Stacks + 1 < other.Traits.CollectsStacks![_players]
                ? other with { Stacks = other.Stacks + 1 }
                : other with { Stacks = 0, Effects = other.Effects.SetItem(StatusEffects.ExtraRoll, BotPawn.Endless) };
    }

    public void SetEffect(PawnRef pawn, StatusEffectId effect, int turns) =>
        _pawns[pawn] = _pawns[pawn] with { Effects = _pawns[pawn].Effects.SetItem(effect, turns) };

    /// <summary>A 6 cures only poison.</summary>
    public void Cure(PawnRef pawn) => RemoveEffect(pawn, StatusEffects.Poison);

    public void PlaceTrap(PawnRef owner)
    {
        if (_pawns[owner] is not { IsOnTrack: true } pawn) return;
        ClearTile(pawn.Tile);
        _traps.Add(new TrapState(owner, pawn.Tile));
    }

    /// <summary>A new thing on the tile replaces the old one.</summary>
    public void ClearTile(int tile)
    {
        _traps.RemoveAll(trap => trap.TrackIndex == tile);
        _runes.RemoveAll(rune => rune.TrackIndex == tile);
        _fires.RemoveAll(fire => fire.TrackIndex == tile);
    }

    /// <summary>The higher, the better for the bot.</summary>
    public double Score() => _worth + _pawns.Values.Sum(pawn => IsOwn(pawn) ? Score(pawn) : -Score(pawn));

    private double Score(BotPawn pawn) => Progress(pawn) + StackWorth(pawn) + StatusWorth(pawn) - (pawn.IsOnTrack && !IsShielded(pawn) ? Loss(pawn) * Risk(pawn) : 0);

    private double StatusWorth(BotPawn pawn) =>
        (pawn.TurnsOf(StatusEffects.Rage) ?? 0) * _weights.RageTurn - (pawn.TurnsOf(StatusEffects.Stunned) ?? 0) * _weights.StunnedTurn;

    private double Progress(BotPawn pawn) => pawn.Steps switch
    {
        null => -_weights.StartBase,
        Board.HomeSteps => Board.HomeSteps + _weights.Home,
        { } steps => steps,
    };

    /// <summary>A full collection has turned into an effect, which is worth as much as its stacks.</summary>
    private double StackWorth(BotPawn pawn) =>
        pawn.IsOnBoard ? (HasFullCollection(pawn) ? pawn.Traits.CollectsStacks![_players] : pawn.Stacks) * pawn.Traits.StackWorth : 0;

    private static bool HasFullCollection(BotPawn pawn) => pawn.Traits.CollectsStacks is not null && pawn.TurnsOf(StatusEffects.ExtraRoll) == BotPawn.Endless;

    /// <summary>What the owner loses when the pawn is captured.</summary>
    private double Loss(BotPawn pawn) =>
        pawn.Steps!.Value + _weights.StartBase * (1 - pawn.Traits.RebirthChance(pawn.Stacks)) + StackWorth(pawn);

    private double Risk(BotPawn pawn)
    {
        var risk = _playbook.Risks.Sum(risk => risk.For(this, pawn));
        if (!pawn.Traits.IsImmune)
            risk += EnemiesOf(pawn).Sum(enemy => enemy.Traits.Threats.Sum(threat => threat.For(this, enemy, pawn)));
        return risk;
    }

    private void SetSteps(PawnRef pawn, int? steps) => _pawns[pawn] = _pawns[pawn] with { Steps = steps };

    private void EnterTile(PawnRef pawn)
    {
        if (_pawns[pawn] is not { IsOnTrack: true } entered) return;
        // The turn of the bot's own move also counts at its end. An enemy moved in the bot's turn has it still ahead.
        if (_runes.RemoveAll(rune => rune.TrackIndex == entered.Tile && rune.Owner.Seat == pawn.Seat) > 0)
            SetEffect(pawn, StatusEffects.Shield, _runeShieldTurns + (IsOwn(entered) ? 1 : 0));
        if (!IsTrapped(entered, entered.Tile)) return;
        _traps.RemoveAll(trap => trap.TrackIndex == entered.Tile);
        Capture(pawn);
    }

    private void RemoveEffect(PawnRef pawn, StatusEffectId effect) =>
        _pawns[pawn] = _pawns[pawn] with { Effects = _pawns[pawn].Effects.Remove(effect) };
}
