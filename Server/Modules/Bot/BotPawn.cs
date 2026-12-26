using System.Collections.Immutable;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>A pawn in the bot's working copy of the board.</summary>
/// <param name="StartTile">Tile where the path of the pawn begins.</param>
/// <param name="Steps">As <see cref="PawnState.Steps"/>.</param>
/// <param name="StepsBeforeMove">As <see cref="PawnState.StepsBeforeMove"/>.</param>
/// <param name="ComesBack">The ability has only a cooldown, so a use is not lost for good.</param>
/// <param name="Effects">Ends of the owner's turn until each status is over, <see cref="Endless"/> when it does not end by itself.</param>
internal sealed record BotPawn(
    PawnRef Ref,
    int StartTile,
    PawnTraits Traits,
    int? Steps,
    int? StepsBeforeMove,
    int Stacks,
    bool AbilityReady,
    bool ComesBack,
    ImmutableDictionary<StatusEffectId, int> Effects)
{
    /// <summary>Far from the largest number, because turns are added and subtracted.</summary>
    public const int Endless = 1000;

    public bool IsOnTrack => Steps < Board.HomeSteps;

    /// <summary>Only for a pawn on the track.</summary>
    public int Tile => TileAt(Steps!.Value);

    public int? TurnsOf(StatusEffectId effect) => Effects.TryGetValue(effect, out var turns) ? turns : null;

    /// <summary>Tiles the pawn has to travel to the given tile, or <c>null</c> when it will not pass it.</summary>
    public int? DistanceTo(int tile)
    {
        if (this is not { IsOnTrack: true, Steps: { } steps }) return null;

        var distance = StepsAt(new PawnLocation(PawnZone.Track, tile))!.Value - steps;
        return distance >= 0 && steps + distance < Board.TrackTilesPerPawn ? distance : null;
    }

    /// <summary>The shorter way round between two pawns on the track, whatever their paths are.</summary>
    public static int TilesBetween(BotPawn source, BotPawn victim)
    {
        var distance = Math.Abs(source.Tile - victim.Tile);
        return Math.Min(distance, Board.TrackLength - distance);
    }

    public int TileAt(int steps) => (StartTile + steps) % Board.TrackLength;

    public int? StepsAt(PawnLocation location) => location.Zone switch
    {
        PawnZone.Track => (location.Index - StartTile + Board.TrackLength) % Board.TrackLength,
        PawnZone.Home => Board.HomeSteps,
        _ => null,
    };
}
