using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The banners of the opponents over the board, in turn order after the viewer. A single one is wider.</summary>
internal sealed partial class OpponentRow : HBoxContainer
{
    public const int Height = PlayerBanner.OpponentHeight;

    private readonly Dictionary<int, PlayerBanner> _panels = [];
    private IReadOnlyList<(int Seat, SeatInfo Player)> _shown = [];

    public OpponentRow()
    {
        CustomMinimumSize = new Vector2(Spacing.ScreenContent, Height);
        Alignment = AlignmentMode.Center;
        HudStyle.Spaced(this, Spacing.Parts);
    }

    public event Action<int>? Pressed;

    /// <summary>By seat.</summary>
    public IReadOnlyDictionary<int, PlayerBanner> Panels => _panels;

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
            if (opponents.Count == 1) banner.CustomMinimumSize = new Vector2(PlayerBanner.DuelWidth, Height);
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
