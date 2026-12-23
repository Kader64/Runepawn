using Godot;
using Runepawn.Client.MatchView.Logic;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Time left in the turn of one player: a bar and the seconds.</summary>
internal sealed partial class TurnTimer : HBoxContainer
{
    private const int HurryMs = 5000;

    private readonly ProgressBar _bar = new()
    {
        ShowPercentage = false,
        MaxValue = MatchTuning.FullTurnMs,
        Step = 0,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Ignore,
    };
    private readonly Label _seconds;

    public TurnTimer(int fontSize)
    {
        _seconds = HudStyle.Outlined(HudStyle.Text(fontSize, HorizontalAlignment.Center), fontSize / 5);
        _seconds.CustomMinimumSize = new Vector2(fontSize * 1.6f, 0);
        HudStyle.Spaced(this, 20);
        AddChild(_bar);
        AddChild(_seconds);
    }

    public void ShowTime(long leftMs)
    {
        var left = Math.Max(0, leftMs);
        _bar.Value = left;
        _bar.Modulate = left < HurryMs ? new Color("ff8a70") : Colors.White;
        _seconds.Text = ((left + 999) / 1000).ToString();
    }
}
