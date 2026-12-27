using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The player is out of the match, which goes on behind the window: either there is no connection, or the bot plays for a player who
/// was away for too long. The window closes by itself when the player is back.
/// </summary>
internal sealed partial class DisconnectedWindow(ILocalizer localizer) : TitledWindow
{
    private Label _text = null!, _condition = null!;
    private Button _return = null!;

    public event Action? ReturnPressed;

    protected override bool CanDismiss => false;
    protected override string TitleKey => "matchview.away.title";

    /// <param name="isOffline">The game is connecting again by itself, so there is nothing to press.</param>
    public void Open(bool isOffline)
    {
        _text.Text = isOffline ? ConnectionBar.TextKey : "matchview.away.text";
        _condition.Text = "matchview.away.no_reward";
        // With the place it stands in, which would stay empty.
        _return.GetParent<Control>().Visible = !isOffline;
        Open();
    }

    /// <summary>How long the player may still return.</summary>
    public void ShowTime(long leftMs) => _condition.Text = localizer.Translate("matchview.away.return_in", PlayerBanner.Clock(leftMs));

    protected override void Fill()
    {
        _text = AddText("", ThemeVariations.NoteLabel, TextSize.Button, UiColors.Cream);
        _condition = AddText("matchview.away.no_reward", ThemeVariations.SubheadingLabel, TextSize.Button, UiColors.Danger);
        _return = AddMainButton("Return", "matchview.away.return", () => ReturnPressed?.Invoke());
    }
}
