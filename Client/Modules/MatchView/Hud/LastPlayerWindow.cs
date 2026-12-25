using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Everybody else is out of the match, so the player has won. The player has to choose: take the win now, or play on against the bots.</summary>
internal sealed partial class LastPlayerWindow : TitledWindow
{
    public event Action? FinishPressed;
    public event Action? PlayOnPressed;

    protected override bool CanDismiss => false;

    /// <param name="isDuel">There was only one opponent.</param>
    public void Open(bool isDuel)
    {
        Title.Text = isDuel ? "matchview.last.title_duel" : "matchview.last.title";
        Open();
    }

    protected override void Fill()
    {
        AddText("matchview.last.text", ThemeVariations.SubheadingLabel, TextSize.Button, UiColors.Amber);
        AddText("matchview.last.note", ThemeVariations.NoteLabel, TextSize.Button, UiColors.Cream);
        AddMainButton("Finish", "matchview.last.finish", () => Choose(FinishPressed));
        AddSecondButton("PlayOn", "matchview.leave.stay", () => Choose(PlayOnPressed));
    }

    private void Choose(Action? choice)
    {
        Close();
        choice?.Invoke();
    }
}
