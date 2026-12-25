using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The number of the round, written into the upper line of the messages. The <see cref="MessageBar"/> shows and hides it with them.
/// The color of the number says when the die counts twice and when the match ends.
/// </summary>
internal sealed partial class RoundLine : HBoxContainer
{
    public const int Height = 72;
    private const float PulseSize = 0.05f, PulseSpeed = 5;
    private static readonly Vector2 Gem = new(32, 32);

    private readonly ILocalizer _localizer;
    private readonly Label _text = HudStyle.Outlined(HudStyle.Text(TextSize.Text, HorizontalAlignment.Center), 16);
    private double _time;

    public RoundLine(ILocalizer localizer)
    {
        _localizer = localizer;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        HudStyle.Spaced(this, 0);
        _text.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = Spacing.Label, ContentMarginRight = Spacing.Label });
        foreach (var part in new Control[] { Line(), Look.Symbol(Look.Ui(UiNames.RoundGem), Gem), _text, Look.Symbol(Look.Ui(UiNames.RoundGem), Gem), Line(isRight: true) }) AddChild(part);
    }

    public RoundInfo Shown { get; private set; }
    public string Text => _text.Text;

    public override void _Process(double delta)
    {
        _time += delta;
        _text.PivotOffset = _text.Size / 2;
        _text.Scale = Vector2.One * (1 + (Shown.Stage == RoundStage.Last ? PulseSize * Mathf.Sin((float)_time * PulseSpeed) : 0));
    }

    public void Show(RoundInfo info)
    {
        if (Visible && info == Shown) return;
        (Shown, Visible) = (info, true);
        _text.AddThemeColorOverride("font_color", info.Stage switch
        {
            RoundStage.Double => UiColors.Amber,
            RoundStage.Ending => UiColors.Ember,
            RoundStage.Last => UiColors.Danger,
            _ => UiColors.Cream,
        });
        _text.Text = info.Limit is not { } limit ? _localizer.Translate("matchview.round.number", info.Round)
            : info.Round == limit ? _localizer.Translate("matchview.round.last")
            : _localizer.Translate("matchview.round.ending", info.Round, limit);
    }

    /// <summary>From the edge of the screen to the gem, brighter next to it.</summary>
    private static TextureRect Line(bool isRight = false)
    {
        var line = Look.Picture(Look.Ui(UiNames.RoundLine), default, TextureRect.StretchModeEnum.Scale);
        line.CustomMinimumSize = new Vector2(0, MessageBar.LineHeight);
        (line.SizeFlagsHorizontal, line.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        line.FlipH = isRight;
        return line;
    }
}
