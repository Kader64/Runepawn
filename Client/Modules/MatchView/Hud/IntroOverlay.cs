using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>Banner with both players, then the draw of who starts. A tap skips it.</summary>
internal sealed partial class IntroOverlay : ColorRect
{
    /// <summary>How many times the light jumps between the players.</summary>
    private const int Jumps = 12;

    private readonly Timeline _timeline;
    private readonly ILocalizer _localizer;
    private readonly PanelContainer _enemy = Card();
    private readonly PanelContainer _own = Card();
    private readonly Label _enemyName = HudStyle.Text(72, HorizontalAlignment.Center);
    private readonly Label _ownName = HudStyle.Text(72, HorizontalAlignment.Center);
    private readonly Label _middle = HudStyle.Text(84, HorizontalAlignment.Center);
    private CancellationTokenSource? _skip;

    public IntroOverlay(Timeline timeline, ILocalizer localizer) => (_timeline, _localizer) = (timeline, localizer);

    public override void _Ready()
    {
        Color = Palette.Night with { A = 0.82f };
        Visible = false;
        var column = HudStyle.Spaced(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 40);
        AddChild(column);
        column.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 70);
        _enemy.AddChild(_enemyName);
        _own.AddChild(_ownName);
        _middle.CustomMinimumSize = new Vector2(0, 220);
        _middle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        foreach (var label in new[] { _enemyName, _ownName })
        {
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }
        foreach (var control in new Control[] { _enemy, _middle, _own }) column.AddChild(control);
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _skip?.Cancel();
    }

    public async Task PlayAsync(string ownName, string enemyName, bool ownStarts, CancellationToken cancellation)
    {
        (_ownName.Text, _enemyName.Text) = (ownName, enemyName);
        _middle.Text = _localizer.Translate("matchview.intro.versus");
        Light(null);
        Visible = true;

        using var skip = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        _skip = skip;
        try
        {
            await _timeline.PlayAsync(MatchTuning.IntroBannerSeconds, t =>
                Modulate = Colors.White with { A = Mathf.Min(1, t * 5) }, skip.Token);

            _middle.Text = _localizer.Translate("matchview.intro.draw");
            await _timeline.PlayAsync(MatchTuning.IntroDrawSeconds, t =>
            {
                // Slows down and stops on the player drawn by the server.
                var jump = Mathf.Min(Jumps, Mathf.FloorToInt((1 - (1 - t) * (1 - t)) * (Jumps + 1)));
                Light(jump % 2 == 0 == ownStarts);
            }, skip.Token);

            _middle.Text = ownStarts
                ? _localizer.Translate("matchview.intro.you_start")
                : _localizer.Translate("matchview.intro.opponent_starts", enemyName);
            await _timeline.WaitAsync(MatchTuning.IntroResultSeconds, skip.Token);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            // Skipped by the player.
        }
        finally
        {
            _skip = null;
            if (IsInstanceValid(this)) Visible = false;
        }
    }

    private void Light(bool? own)
    {
        Paint(_own, Palette.Own, own == true);
        Paint(_enemy, Palette.Enemy, own == false);
    }

    private static void Paint(PanelContainer card, Color color, bool lit) => card.AddThemeStyleboxOverride("panel",
        HudStyle.Box(color.Darkened(lit ? 0.05f : 0.35f), radius: 36, margin: 50, border: lit ? Palette.Gold : color.Darkened(0.35f), borderWidth: 10));

    private static PanelContainer Card() => new() { MouseFilter = MouseFilterEnum.Ignore };
}
