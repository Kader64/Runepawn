using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The player has a place, but the others still play. The player has to choose: watch them, or leave without a penalty.</summary>
internal sealed partial class FinishedWindow(ILocalizer localizer) : TitledWindow
{
    private Label _others = null!;

    public event Action? LeavePressed;

    /// <summary>The place cannot be taken back, so there is nothing to cancel.</summary>
    protected override bool CanDismiss => false;

    /// <param name="playing">How many players have not finished yet.</param>
    public void Open(int place, int playing)
    {
        Title.Text = localizer.Translate("matchview.finished.title", localizer.Translate($"matchview.place.{place}"));
        _others.Text = localizer.Translate($"matchview.finished.playing_{playing}");
        Open();
    }

    protected override void Fill()
    {
        Title.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        Title.AddThemeColorOverride("font_color", UiColors.Amber);
        AddText("matchview.result.won_text", ThemeVariations.SubheadingLabel, TextSize.Subheading);
        _others = AddText("", ThemeVariations.NoteLabel, TextSize.Text, UiColors.Pale);
        AddMainButton("Watch", "matchview.finished.watch", Close);
        AddSecondButton("Leave", "matchview.menu.leave", () => LeavePressed?.Invoke());
        AddText("matchview.finished.no_penalty", ThemeVariations.NoteLabel, TextSize.Text, UiColors.Pale);
    }
}
