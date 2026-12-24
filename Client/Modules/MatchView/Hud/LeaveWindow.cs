using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Asks before leaving for good: what happens to the match, and whether there is a penalty.</summary>
internal sealed partial class LeaveWindow : TitledWindow
{
    private Label _result = null!;
    private Label _penalty = null!;

    public event Action? LeaveConfirmed;

    protected override string TitleKey => "matchview.leave.title";

    /// <param name="result">What leaving now means for the match.</param>
    /// <param name="penalty">The player will have to wait before the next match.</param>
    public void Open(string result, bool penalty)
    {
        _result.Text = result;
        _penalty.Visible = penalty;
        Open();
    }

    protected override void Fill()
    {
        _result = AddText("", ThemeVariations.NoteLabel, TextSize.Button, UiColors.Cream);
        _penalty = AddText("matchview.leave.penalty", ThemeVariations.SubheadingLabel, TextSize.Button, UiColors.Danger);
        AddMainButton("Stay", "matchview.leave.stay", Close);
        AddSecondButton("Confirm", "matchview.leave.confirm", () =>
        {
            Close();
            LeaveConfirmed?.Invoke();
        });
    }
}
