using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>Covers the menu during a search and shows its time.</summary>
internal sealed partial class SearchOverlay : Control
{
    /// <summary>How long the found match is celebrated before its screen opens.</summary>
    private const float FoundSeconds = 0.5f;

    private readonly Motion _motion = new();
    private Label _title = null!;
    private Label _time = null!;
    private Label _slow = null!;
    private Label _error = null!;
    private Button _cancel = null!;
    private SearchPlayers _players = null!;
    private bool _four;

    public event Action? CancelPressed;

    public override void _Ready()
    {
        AddChild(_motion);
        _title = GetNode<Label>("%SearchTitle");
        _time = GetNode<Label>("%SearchTime");
        _slow = GetNode<Label>("%SearchSlow");
        _error = GetNode<Label>("%SearchError");
        _players = GetNode<SearchPlayers>("%SearchPlayers");
        _cancel = GetNode<Button>("%Cancel");
        _cancel.Pressed += () => CancelPressed?.Invoke();
    }

    /// <param name="own">Stands first among those who wait.</param>
    public void ShowState(MatchSearch search, PlayerSummary? own)
    {
        var (state, error) = (search.State, search.Error);
        _four = search.Mode == GameMode.FourPlayers;
        _title.Text = state switch
        {
            SearchState.Joining => "menu.search.joining",
            SearchState.Cancelling => "menu.search.cancelling",
            SearchState.Found => search.Mode == GameMode.Duel1v1 ? "menu.search.found" : "menu.search.found_four",
            _ => _four ? "menu.search.searching_four" : "menu.search.searching",
        };
        _cancel.Disabled = state is not (SearchState.Joining or SearchState.Searching);
        _error.Text = error is null ? "" : $"error.{error.Code}";
        // An error takes the same place.
        _players.Visible = _four && error is null && state == SearchState.Searching;
        if (!_players.Visible) return;

        // Until the first message the player is the only one known.
        var waiting = search.Progress?.Players ?? (own is null ? [] : [own]);
        _players.ShowPlayers([.. waiting.OrderByDescending(p => p.Player == own?.Player).Select(p => p.DisplayName)], search.Progress?.PlayersNeeded ?? 4);
    }

    /// <summary>The ring shines with a sound.</summary>
    public void ShowFound(Action done)
    {
        UiSound.Play(this, SoundNames.MatchFound);
        GetNode<RuneRing>("Page/Ring").Flash(FoundSeconds);
        _motion.Play(FoundSeconds, _ => { }, done);
    }

    public void ShowTime(TimeSpan elapsed, bool slow)
    {
        _time.Text = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";
        // Keeps its place, so the button below does not jump under the finger. An error takes the same place.
        _slow.Modulate = slow && !_four && _error.Text == "" ? Colors.White : Colors.Transparent;
    }
}
