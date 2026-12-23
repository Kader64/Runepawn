using Godot;
using Runepawn.Client.MatchView.Stage;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Asks before leaving for good: what happens to the match, and whether there is a penalty.</summary>
internal sealed partial class LeaveWindow : MatchWindow
{
    private Label _result = null!;
    private Label _penalty = null!;

    public event Action? LeaveConfirmed;

    /// <param name="result">What leaving now means for the match.</param>
    /// <param name="penalty">The player will have to wait before the next match.</param>
    public void Open(string result, bool penalty)
    {
        _result.Text = result;
        _penalty.Visible = penalty;
        Visible = true;
    }

    protected override void Build()
    {
        AddTitle("matchview.leave.title");
        AddOrnament(160);
        _result = AddText(228, 50);
        _penalty = AddText(327, 50, Palette.Danger, outlined: true);
        _penalty.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _penalty.Text = "matchview.leave.penalty";
        var bottom = AddButtons(419, "matchview.leave.stay", () => Visible = false, "matchview.leave.confirm", () =>
        {
            Visible = false;
            LeaveConfirmed?.Invoke();
        });
        SetHeight(bottom + 64);
        AddCross();
        Dismissed += () => Visible = false;
    }
}
