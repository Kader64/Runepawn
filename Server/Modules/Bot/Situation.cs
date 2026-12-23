using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>
/// The bot's working copy of what it sees. It changes the copy according to the preview of an action and compares the scores.
/// The chances are estimates of how a player would judge the board, not game rules.
/// </summary>
internal sealed class Situation
{
    private const int DiceSides = 6;

    private sealed record Pawn(PawnRef Ref, PawnTypeId Type, int? Steps, int? PoisonTurns)
    {
        public bool IsOnTrack => Steps < Board.TrackTilesPerPawn;
    }

    private readonly BotWeights _weights;
    private readonly int _seat;
    private readonly Dictionary<PawnRef, Pawn> _pawns;
    private readonly List<TrapState> _traps;

    public Situation(GameView view, BotWeights weights)
    {
        _weights = weights;
        _seat = view.ViewerSeat;
        _traps = [.. view.OwnTraps];
        _pawns = view.Seats.SelectMany(seat => seat.Pawns).ToDictionary(
            pawn => pawn.Pawn,
            pawn => new Pawn(pawn.Pawn, pawn.Type, pawn.Steps,
                pawn.Effects.FirstOrDefault(effect => effect.Id == StatusEffects.Poison)?.TurnsLeft));
    }

    public PawnTypeId TypeOf(PawnRef pawn) => _pawns[pawn].Type;

    public void Move(PawnRef pawn, PawnLocation destination) =>
        _pawns[pawn] = _pawns[pawn] with { Steps = StepsAt(pawn.Seat, destination) };

    public void Swap(PawnRef first, PawnRef second)
    {
        var (a, b) = (_pawns[first], _pawns[second]);
        _pawns[first] = a with { Steps = b.Steps };
        _pawns[second] = b with { Steps = a.Steps };
    }

    public void Capture(PawnRef pawn) => _pawns[pawn] = _pawns[pawn] with { Steps = null, PoisonTurns = null };

    public void Poison(PawnRef pawn) => _pawns[pawn] = _pawns[pawn] with { PoisonTurns = _weights.AssumedPoisonTurns };

    public void Cure(PawnRef pawn) => _pawns[pawn] = _pawns[pawn] with { PoisonTurns = null };

    public void PlaceTrap(PawnRef owner)
    {
        if (_pawns[owner] is { IsOnTrack: true, Steps: { } steps })
            _traps.Add(new TrapState(owner, TileAt(owner.Seat, steps)));
    }

    /// <summary>The higher, the better for the bot.</summary>
    public double Score() => _pawns.Values.Sum(pawn => pawn.Ref.Seat == _seat ? OwnScore(pawn) : -EnemyScore(pawn));

    private double OwnScore(Pawn pawn) =>
        Progress(pawn) - Loss(pawn) * (_weights.Danger * ChanceOfCapture(pawn) + _weights.Poison * ChanceOfPoisoning(pawn));

    private double EnemyScore(Pawn pawn) =>
        Progress(pawn) - Loss(pawn) * (_weights.Threat * ChanceOfCapture(pawn) + _weights.Poison * ChanceOfPoisoning(pawn)
            + ChanceOfTrap(pawn));

    private double Progress(Pawn pawn) => pawn.Steps switch
    {
        null => -_weights.StartBase,
        Board.HomeSteps => Board.HomeSteps + _weights.Home,
        { } steps => steps,
    };

    /// <summary>What the owner loses when the pawn is captured.</summary>
    private double Loss(Pawn pawn) => (pawn.Steps ?? 0) + _weights.StartBase;

    /// <summary>Chance that one enemy roll reaches the pawn.</summary>
    private double ChanceOfCapture(Pawn pawn)
    {
        if (pawn is not { IsOnTrack: true, Steps: { } steps }) return 0;

        var seat = pawn.Ref.Seat;
        var tile = TileAt(seat, steps);
        // Whoever attacks a Trapper standing on its own trap is captured instead.
        if (_traps.Any(trap => trap.Owner == pawn.Ref && trap.TrackIndex == tile)) return 0;

        var attackers = _pawns.Values.Where(p => p.Ref.Seat != seat && p.Type != PawnTypes.Jester).ToList();
        // On a start tile only a pawn leaving its StartBase captures.
        if (Board.DuelStartTiles.Contains(tile))
            return attackers.Any(p => p.Steps is null && StartTile(p.Ref.Seat) == tile) ? 1.0 / DiceSides : 0;

        return attackers.Select(p => DistanceTo(p, tile)).Where(d => d is >= 1 and <= DiceSides).Distinct().Count()
            / (double)DiceSides;
    }

    private double ChanceOfPoisoning(Pawn pawn)
    {
        if (pawn is not { IsOnTrack: true, Steps: { } steps, PoisonTurns: { } turns }) return 0;

        // The HomeLane removes the poison.
        var tilesToSafety = Board.TrackTilesPerPawn - steps;
        return Math.Clamp(1 - turns * _weights.TilesPerTurn / tilesToSafety, 0, 1);
    }

    private double ChanceOfTrap(Pawn enemy)
    {
        if (enemy.Type == PawnTypes.Jester) return 0;

        var approaching = _traps.Count(trap => _pawns[trap.Owner].Steps is not (null or Board.HomeSteps)
            && DistanceTo(enemy, trap.TrackIndex) is { } distance && distance >= 1 && distance <= _weights.TrapRange);
        return Math.Min(1, approaching * _weights.TrapHitChance);
    }

    /// <summary>Tiles the pawn has to travel to the given tile, or <c>null</c> when it will not pass it.</summary>
    private static int? DistanceTo(Pawn pawn, int tile)
    {
        if (pawn is not { IsOnTrack: true, Steps: { } steps }) return null;

        var distance = StepsAt(pawn.Ref.Seat, new PawnLocation(PawnZone.Track, tile))!.Value - steps;
        return distance >= 0 && steps + distance < Board.TrackTilesPerPawn ? distance : null;
    }

    private static int StartTile(int seat) => Board.DuelStartTiles[seat];

    private static int TileAt(int seat, int steps) => (StartTile(seat) + steps) % Board.TrackLength;

    private static int? StepsAt(int seat, PawnLocation location) => location.Zone switch
    {
        PawnZone.Track => (location.Index - StartTile(seat) + Board.TrackLength) % Board.TrackLength,
        PawnZone.HomeLane => Board.TrackTilesPerPawn + location.Index,
        PawnZone.Home => Board.HomeSteps,
        _ => null,
    };
}
