using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The opponents over the board, in turn order after the viewer: one wide banner in a duel, a tile for each of them otherwise.
/// </summary>
internal sealed partial class OpponentRow : Control
{
    public const int Height = EnemyBanner.Height;
    private const int Gap = 12;

    private readonly ILocalizer _localizer;
    private readonly Dictionary<int, EnemyBanner> _banner = [];
    private readonly Dictionary<int, OpponentTile> _tiles = [];

    public OpponentRow(ILocalizer localizer)
    {
        _localizer = localizer;
        CustomMinimumSize = new Vector2(HudStyle.ContentWidth, Height);
    }

    public IReadOnlyDictionary<int, OpponentTile> Tiles => _tiles;

    /// <summary>Creates the panels on the first call. The players of a match never change.</summary>
    public void ShowSeats(IReadOnlyList<MatchSeat> seats, int viewerSeat)
    {
        if (GetChildCount() > 0) return;
        MatchSeat[] opponents = [.. seats.Where(seat => seat.Seat != viewerSeat).OrderBy(seat => Palette.TurnsAfter(seat.Seat, viewerSeat, seats.Count))];
        if (opponents is [var only])
        {
            var banner = _banner[only.Seat] = new EnemyBanner(_localizer);
            AddChild(banner);
            banner.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            banner.ShowName(only.Player.DisplayName);
            return;
        }

        var row = HudStyle.Spaced(new HBoxContainer(), Gap);
        AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var opponent in opponents)
        {
            var tile = _tiles[opponent.Seat] =
                new OpponentTile(opponent.Player.DisplayName, Palette.TurnsAfter(opponent.Seat, viewerSeat, seats.Count));
            row.AddChild(tile);
        }
    }

    /// <param name="isStandIn">A bot plays for a player who is away or left. A bot from the start needs no such note.</param>
    public void ShowBot(int seat, bool isStandIn)
    {
        if (_banner.TryGetValue(seat, out var banner)) banner.ShowBot(isStandIn);
        else _tiles[seat].ShowBot(isStandIn);
    }

    public void ShowHomes(int seat, int count)
    {
        if (_banner.TryGetValue(seat, out var banner)) banner.ShowHomes(count);
        else if (_tiles.TryGetValue(seat, out var tile)) tile.ShowHomes(count);
    }

    public void ShowTime(long leftMs)
    {
        foreach (var banner in _banner.Values) banner.ShowTime(leftMs);
        foreach (var tile in _tiles.Values) tile.ShowTime(leftMs);
    }

    public void ShowActiveSeat(int seat)
    {
        foreach (var (owner, banner) in _banner) banner.SetActive(owner == seat);
        foreach (var (owner, tile) in _tiles) tile.SetActive(owner == seat);
    }
}
