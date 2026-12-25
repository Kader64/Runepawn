using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The banners of the opponents over the board, in turn order after the viewer. Up to two of them leave the right end of the row to the menu button.</summary>
internal sealed partial class OpponentRow : HBoxContainer
{
    public const int Height = PlayerBanner.OpponentHeight;

    /// <summary>One opponent, and each of two opponents next to the menu button.</summary>
    private const int DuelWidth = 504, PairWidth = 448;

    private readonly Dictionary<int, PlayerBanner> _panels = [];
    private IReadOnlyList<(int Seat, SeatInfo Player)> _shown = [];

    public OpponentRow()
    {
        CustomMinimumSize = new Vector2(Spacing.ScreenContent, Height);
        HudStyle.Spaced(this, Spacing.Small);
    }

    public event Action<int>? Pressed;

    /// <summary>By seat.</summary>
    public IReadOnlyDictionary<int, PlayerBanner> Panels => _panels;

    public bool HasRoomForMenu => _shown.Count < 3;

    /// <param name="opponents">In turn order after the viewer.</param>
    public void ShowSeats(IReadOnlyList<(int Seat, SeatInfo Player)> opponents)
    {
        // Every snapshot repeats the same players.
        if (opponents.SequenceEqual(_shown)) return;
        _shown = opponents;
        Look.Clear(this);
        _panels.Clear();
        foreach (var (seat, player) in opponents)
        {
            var banner = _panels[seat] = new PlayerBanner(player);
            if (HasRoomForMenu) banner.CustomMinimumSize = new Vector2(opponents.Count == 1 ? DuelWidth : PairWidth, Height);
            // Three share the whole row.
            else banner.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            banner.Pressed += () => Pressed?.Invoke(seat);
            AddChild(banner);
        }
    }

    public void ShowTime(long leftMs)
    {
        foreach (var panel in _panels.Values) panel.ShowTime(leftMs);
    }

    public void ShowActiveSeat(int? seat)
    {
        foreach (var (owner, panel) in _panels) panel.SetActive(owner == seat);
    }
}
