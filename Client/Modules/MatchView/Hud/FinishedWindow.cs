using Godot;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The player has a place, but the others still play. The player may watch them or leave without a penalty.</summary>
internal sealed partial class FinishedWindow(ILocalizer localizer) : MatchWindow
{
    private Label _place = null!;
    private Label _others = null!;

    public event Action? LeavePressed;

    /// <param name="playing">How many players have not finished yet.</param>
    public void Open(int place, int playing)
    {
        _place.Text = localizer.Translate("matchview.finished.title", localizer.Translate($"matchview.place.{place}"));
        _others.Text = localizer.Translate($"matchview.finished.playing_{playing}");
        Visible = true;
    }

    protected override void Build()
    {
        _place = AddTitle("", 48, 124, Palette.Amber);
        _place.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        AddOrnament(200);
        AddText(252, 54, outlined: true).Text = localizer.Translate("matchview.result.won_text");
        _others = AddText(326, 44, Palette.Pale);
        var bottom = AddButtons(426, "matchview.finished.watch", () => Visible = false, "matchview.menu.leave", () => LeavePressed?.Invoke());
        AddText(bottom + 18, 42, Palette.Pale).Text = localizer.Translate("matchview.finished.no_penalty");
        SetHeight(bottom + 136);
    }
}
