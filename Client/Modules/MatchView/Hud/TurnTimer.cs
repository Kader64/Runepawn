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
    private readonly int _fontSize;

    public TurnTimer(int fontSize)
    {
        _fontSize = fontSize;
        _seconds = HudStyle.Outlined(HudStyle.Text(fontSize, HorizontalAlignment.Center), fontSize / 5);
        _seconds.CustomMinimumSize = new Vector2(fontSize * 1.6f, 0);
        HudStyle.Spaced(this, 20);
        AddChild(_bar);
        AddChild(_seconds);
    }

    public override void _Ready()
    {
        // The usual digits of this font have different heights and hang below the line, so they would not stand level with the bar.
        var digits = new FontVariation
        {
            BaseFont = _seconds.GetThemeFont("font"),
            OpentypeFeatures = new Godot.Collections.Dictionary { ["lnum"] = 1, ["tnum"] = 1 },
        };
        // Digits have nothing below the line, so the middle of the line is lower than the middle of the bar.
        var up = Mathf.RoundToInt(_fontSize * 0.066f);
        digits.SetSpacing(TextServer.SpacingType.Top, -up);
        digits.SetSpacing(TextServer.SpacingType.Bottom, up);
        _seconds.AddThemeFontOverride("font", digits);
    }

    public void ShowTime(long leftMs)
    {
        var left = Math.Max(0, leftMs);
        _bar.Value = left;
        _bar.Modulate = left < HurryMs ? new Color("ff8a70") : Colors.White;
        _seconds.Text = ((left + 999) / 1000).ToString();
    }
}
