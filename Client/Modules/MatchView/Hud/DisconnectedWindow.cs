using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The bot plays for a player who was away for too long. The match goes on behind the window until they return.</summary>
internal sealed partial class DisconnectedWindow : TitledWindow
{
    public event Action? ReturnPressed;

    protected override bool CanDismiss => false;
    protected override string TitleKey => "matchview.away.title";

    protected override void Fill()
    {
        AddText("matchview.away.text", ThemeVariations.NoteLabel, TextSize.Button, UiColors.Cream);
        AddText("matchview.away.no_reward", ThemeVariations.SubheadingLabel, TextSize.Button, UiColors.Danger);
        AddMainButton("Return", "matchview.away.return", () => ReturnPressed?.Invoke());
    }
}
