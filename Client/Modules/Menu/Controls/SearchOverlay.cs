using Godot;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Menu;

/// <summary>Covers the menu during a search and shows its time.</summary>
internal sealed partial class SearchOverlay : Control
{
    private Label _title = null!;
    private Label _time = null!;
    private Label _slow = null!;
    private Label _error = null!;
    private Button _cancel = null!;

    public event Action? CancelPressed;

    public override void _Ready()
    {
        WholeScreen.Cover(GetNode<Control>("Shade"));
        _title = GetNode<Label>("%SearchTitle");
        _time = GetNode<Label>("%SearchTime");
        _slow = GetNode<Label>("%SearchSlow");
        _error = GetNode<Label>("%SearchError");
        _cancel = GetNode<Button>("%Cancel");
        _cancel.Pressed += () => CancelPressed?.Invoke();
    }

    public void ShowState(SearchState state, Contracts.Common.Error? error)
    {
        _title.Text = state switch
        {
            SearchState.Joining => "menu.search.joining",
            SearchState.Cancelling => "menu.search.cancelling",
            SearchState.Found => "menu.search.found",
            _ => "menu.search.searching",
        };
        _cancel.Disabled = state is not (SearchState.Joining or SearchState.Searching);
        _error.Text = error is null ? "" : $"error.{error.Code}";
    }

    public void ShowTime(TimeSpan elapsed, bool slow)
    {
        _time.Text = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";
        // Keeps its place, so the button below does not jump under the finger.
        _slow.Modulate = slow ? Colors.White : Colors.Transparent;
    }
}
