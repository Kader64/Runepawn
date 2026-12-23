using System.Collections.Immutable;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Server.Bot;

/// <summary>A pawn in the bot's working copy of the board.</summary>
/// <param name="Steps">As <see cref="PawnState.Steps"/>.</param>
/// <param name="Effects">Turns left of each status.</param>
internal sealed record BotPawn(
    PawnRef Ref,
    PawnTraits Traits,
    int? Steps,
    int Stacks,
    bool AbilityReady,
    ImmutableDictionary<StatusEffectId, int> Effects)
{
    public bool IsOnTrack => Steps < Board.TrackTilesPerPawn;

    /// <summary>Only for a pawn on the track.</summary>
    public int Tile => TileAt(Ref.Seat, Steps!.Value);

    public int? TurnsOf(StatusEffectId effect) => Effects.TryGetValue(effect, out var turns) ? turns : null;

    /// <summary>Tiles the pawn has to travel to the given tile, or <c>null</c> when it will not pass it.</summary>
    public int? DistanceTo(int tile)
    {
        if (this is not { IsOnTrack: true, Steps: { } steps }) return null;

        var distance = StepsAt(Ref.Seat, new PawnLocation(PawnZone.Track, tile))!.Value - steps;
        return distance >= 0 && steps + distance < Board.TrackTilesPerPawn ? distance : null;
    }

    /// <summary>The shorter way round between two pawns on the track, whatever their paths are.</summary>
    public static int TilesBetween(BotPawn first, BotPawn second)
    {
        var distance = Math.Abs(first.Tile - second.Tile);
        return Math.Min(distance, Board.TrackLength - distance);
    }

    public static int TileAt(int seat, int steps) => (Board.DuelStartTiles[seat] + steps) % Board.TrackLength;

    public static int? StepsAt(int seat, PawnLocation location) => location.Zone switch
    {
        PawnZone.Track => (location.Index - Board.DuelStartTiles[seat] + Board.TrackLength) % Board.TrackLength,
        PawnZone.HomeLane => Board.TrackTilesPerPawn + location.Index,
        PawnZone.Home => Board.HomeSteps,
        _ => null,
    };
}
