using Godot;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The opponents over the board, in turn order after the viewer: one wide banner in a duel, a tile for each of them otherwise.
/// </summary>
internal sealed partial class OpponentRow : HBoxContainer
{
    public const int Height = OpponentPanel.Height;
    private const int Gap = 12;

    private readonly ILocalizer _localizer;
    private readonly Dictionary<int, OpponentPanel> _panels = [];
    private IReadOnlyList<(int Seat, SeatInfo Player)> _shown = [];

    public OpponentRow(ILocalizer localizer)
    {
        _localizer = localizer;
        CustomMinimumSize = new Vector2(HudStyle.OpponentWidth, Height);
        HudStyle.Spaced(this, Gap);
    }

    /// <summary>By seat.</summary>
    public IReadOnlyDictionary<int, OpponentPanel> Panels => _panels;

    /// <param name="opponents">In turn order after the viewer.</param>
    public void ShowSeats(IReadOnlyList<(int Seat, SeatInfo Player)> opponents)
    {
        // Every snapshot repeats the same players.
        if (opponents.SequenceEqual(_shown)) return;
        _shown = opponents;
        foreach (var panel in _panels.Values)
        {
            RemoveChild(panel);
            panel.QueueFree();
        }
        _panels.Clear();
        foreach (var (seat, player) in opponents)
            AddChild(_panels[seat] = opponents.Count == 1 ? new EnemyBanner(player, _localizer) : new OpponentTile(player));
    }

    /// <param name="isStandIn">A bot plays for a player who is away or left. A bot from the start needs no such note.</param>
    public void ShowBot(int seat, bool isStandIn) => _panels[seat].ShowBot(isStandIn);

    public void ShowHomes(int seat, int count)
    {
        if (_panels.TryGetValue(seat, out var panel)) panel.ShowHomes(count);
    }

    public void ShowWaiting(int seat, IReadOnlyList<StatusEffectId> effects)
    {
        if (_panels.TryGetValue(seat, out var panel)) panel.WaitingEffects.Show(effects);
    }

    public void ShowTime(long leftMs)
    {
        foreach (var panel in _panels.Values) panel.ShowTime(leftMs);
    }

    public void ShowActiveSeat(int seat)
    {
        foreach (var (owner, panel) in _panels) panel.SetActive(owner == seat);
    }
}
