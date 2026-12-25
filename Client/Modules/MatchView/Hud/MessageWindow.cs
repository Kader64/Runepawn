using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>A match without a winner, or a problem the player must know about. The match cannot go on, so there is nothing to cancel.</summary>
internal sealed partial class MessageWindow : TitledWindow
{
    private Label _text = null!, _penalty = null!;
    private Button _main = null!;
    private Button _menu = null!;
    private bool _canRetry;

    /// <summary>The player goes back to the menu.</summary>
    public event Action? Left;
    /// <summary>The player wants to try again.</summary>
    public event Action? RetryPressed;

    protected override bool CanDismiss => false;

    /// <param name="canRetry">Trying again is then the main button, and the way back to the menu stands below it.</param>
    /// <param name="penalty">What being away costs, if anything.</param>
    public void Open(string titleKey, string text, bool canRetry = false, string penalty = "")
    {
        (Title.Text, _text.Text, _canRetry) = (titleKey, text, canRetry);
        _text.Visible = text != "";
        (_penalty.Text, _penalty.Visible) = (penalty, penalty != "");
        _main.Text = canRetry ? "ui.retry" : "matchview.result.menu";
        _menu.Visible = canRetry;
        Open();
    }

    protected override void Fill()
    {
        _text = AddText("", ThemeVariations.NoteLabel, TextSize.Button);
        _penalty = AddText("", ThemeVariations.SubheadingLabel, TextSize.Button, UiColors.Danger);
        _main = AddMainButton("Main", "", () =>
        {
            if (_canRetry) RetryPressed?.Invoke();
            else Left?.Invoke();
        });
        _menu = AddSecondButton("Menu", "matchview.result.menu", () => Left?.Invoke());
    }
}
