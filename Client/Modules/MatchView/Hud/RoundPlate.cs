using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>The number of the round above the board. Its color says when the die counts twice and when the match ends.</summary>
internal sealed partial class RoundPlate : PanelContainer
{
    public const int Height = 72;
    private const float PulseSize = 0.05f, PulseSpeed = 5;

    private readonly ILocalizer _localizer;
    private readonly Label _text = HudStyle.Text(TextSize.Text, HorizontalAlignment.Center);
    private double _time;

    public RoundPlate(ILocalizer localizer)
    {
        _localizer = localizer;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddChild(_text);
    }

    public RoundInfo Shown { get; private set; }
    public string Text => _text.Text;

    public override void _Process(double delta)
    {
        _time += delta;
        PivotOffset = Size / 2;
        Scale = Vector2.One * (1 + (Shown.Stage == RoundStage.Last ? PulseSize * Mathf.Sin((float)_time * PulseSpeed) : 0));
    }

    public void Show(RoundInfo info)
    {
        if (Visible && info == Shown) return;
        (Shown, Visible) = (info, true);
        ThemeTypeVariation = info.Stage switch
        {
            RoundStage.Double => ThemeVariations.RoundDoublePanel,
            RoundStage.Ending => ThemeVariations.RoundEndingPanel,
            RoundStage.Last => ThemeVariations.RoundLastPanel,
            _ => ThemeVariations.RoundPanel,
        };
        // Dark letters on gold need no outline.
        if (info.Stage == RoundStage.Double)
        {
            _text.ThemeTypeVariation = ThemeVariations.NamePlateLabel;
            _text.RemoveThemeConstantOverride("outline_size");
            _text.RemoveThemeConstantOverride("shadow_outline_size");
        }
        else HudStyle.Outlined(_text, 14);
        _text.Text = Words(info);
        // A shorter text also makes the plate narrower. It grows again to both sides.
        ResetSize();
    }

    private string Words(RoundInfo info)
    {
        var text = info.Left switch
        {
            1 => _localizer.Translate("matchview.round.last"),
            { } left => _localizer.Translate(Plurals.Key("matchview.round.left", left), left),
            null => _localizer.Translate("matchview.round.number", info.Round),
        };
        if (info.ToDouble is { } wait) return $"{text}  ·  {_localizer.Translate("matchview.round.double_in", wait)}";
        return info.IsDouble ? $"{text}  ·  {_localizer.Translate("matchview.round.double")}" : text;
    }
}
