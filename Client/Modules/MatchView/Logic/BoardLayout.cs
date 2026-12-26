using Godot;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Where everything stands on the board, as the viewer sees it: the viewer's side is always at +Z, the bottom of the screen.
/// One unit is one tile and the walking surface is at y = 0. This is geometry only, no rules.
/// </summary>
/// <param name="players">Number of players in the match.</param>
internal sealed class BoardLayout(int viewerSeat, int players)
{
    /// <summary>Runs of tiles seen from seat 0, clockwise from its start tile: first tile, direction, number of tiles.</summary>
    private static readonly (Vector2I From, Vector2I Step, int Count)[] TrackRuns =
    [
        (new(-1, 4), new(0, -1), 4),
        (new(-2, 1), new(-1, 0), 4),
        (new(-5, 0), new(0, -1), 1),
        (new(-5, -1), new(1, 0), 5),
        (new(-1, -2), new(0, -1), 4),
        (new(0, -5), new(1, 0), 1),
        (new(1, -5), new(0, 1), 5),
        (new(2, -1), new(1, 0), 4),
        (new(5, 0), new(0, 1), 1),
        (new(5, 1), new(-1, 0), 5),
        (new(1, 2), new(0, 1), 4),
        (new(0, 5), new(-1, 0), 1),
        (new(-1, 5), new(0, -1), 1),
    ];

    private static readonly Vector3[] Track =
        [.. TrackRuns.SelectMany(run => Enumerable.Range(0, run.Count).Select(i => run.From + run.Step * i))
            .Select(tile => new Vector3(tile.X, 0, tile.Y))];

    private const int TilesPerSide = Board.TrackLength / 4;

    private static readonly Vector3 BaseCentre = new(-3.5f, 0, 3.5f);

    /// <summary>Quarter turns from the bottom of the screen to the side of a player, clockwise.</summary>
    public int QuartersTo(int seat) => (Side(seat) - Side(viewerSeat) + 4) % 4;

    /// <summary>
    /// Where the die of a player rolls: in the empty corner next to their arm of the cross, or in the middle of their start base
    /// when every corner has one.
    /// </summary>
    public Vector3 DiceTray(int seat) =>
        FromSeat(seat, players == Board.MinPlayers ? new Vector3(2.9f, 0, 2.9f) : BaseCentre);

    /// <summary>The die is smaller when it rolls between the pawns in a start base.</summary>
    public float DiceSize => players == Board.MinPlayers ? 0.92f : 0.78f;

    /// <summary>Pawns that wait in the start base or have come home are smaller, so that they are not taken for pawns on the track.</summary>
    public static float PawnScale(PawnLocation location) => location.Zone == PawnZone.Track ? 1 : 0.7f;

    public Vector3 Position(PawnRef pawn, PawnLocation location) => location.Zone switch
    {
        PawnZone.Track => FromSeat(0, Track[location.Index]),
        PawnZone.StartBase => FromSeat(pawn.Seat, BaseCentre + Corner(pawn.Slot) * 0.75f),
        PawnZone.Home => FromSeat(pawn.Seat, new Vector3(0, 0.05f, 1 + location.Index)),
        _ => throw new ArgumentOutOfRangeException(nameof(location)),
    };

    /// <summary>
    /// Tiles a pawn passes on its way, without the first and with the last one. In home it goes over the free places to its own.
    /// </summary>
    public IReadOnlyList<PawnLocation> Path(int seat, PawnLocation from, PawnLocation to)
    {
        var (first, last) = (Steps(seat, from), Steps(seat, to));
        if (first is null || last is null || first == last) return [to];

        var direction = Math.Sign(last.Value - first.Value);
        var path = Enumerable.Range(1, Math.Abs(last.Value - first.Value)).Select(i => first.Value + i * direction)
            .Where(steps => steps < Board.HomeSteps)
            .Select(steps => new PawnLocation(PawnZone.Track, Modulo(Board.StartTiles[players][seat] + steps)));
        return to.Zone != PawnZone.Home ? [.. path]
            : [.. path, .. Enumerable.Range(to.Index, Board.PawnsPerPlayer - to.Index).Reverse().Select(place => new PawnLocation(PawnZone.Home, place))];
    }

    /// <summary>From the first tile of the player, <c>null</c> in the start base.</summary>
    public int? Steps(int seat, PawnLocation location) => location.Zone switch
    {
        PawnZone.Track => Modulo(location.Index - Board.StartTiles[players][seat]),
        PawnZone.Home => Board.HomeSteps,
        _ => null,
    };

    private static int Modulo(int index) => (index + Board.TrackLength) % Board.TrackLength;

    private static Vector3 Corner(int slot) => new(slot % 2 == 0 ? -1 : 1, 0, slot < 2 ? -1 : 1);

    /// <summary>Side of the board where a player sits, clockwise from seat 0.</summary>
    private int Side(int seat) => Board.StartTiles[players][seat] / TilesPerSide;

    /// <summary>Turns a position on the viewer's side to the side of another player, a quarter turn for each side in between.</summary>
    private Vector3 FromSeat(int seat, Vector3 position)
    {
        for (var turns = QuartersTo(seat); turns > 0; turns--) position = new Vector3(-position.Z, position.Y, position.X);
        return position;
    }
}
