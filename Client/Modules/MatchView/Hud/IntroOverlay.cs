using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The whole screen before a match. The players slide in, two from both sides with the sign between them and more of them one after
/// another from the left. Then everyone but the player who starts gets dark. A tap skips it.
/// The design exists for a tall and for a short screen, and heights between them are interpolated.
/// </summary>
internal sealed partial class IntroOverlay : Control
{
    private const float DesignWidth = 1080, Tall = 2400, Short = 1720;
    /// <summary>How far a plate and the sign go beyond their place before they settle, as in Godot's Back transition.</summary>
    private const float Overshoot = 1.1f, VersusOvershoot = 2.2f;
    private static readonly Color Unlit = new(0.55f, 0.52f, 0.62f);

    private readonly Timeline _timeline;
    private readonly ILocalizer _localizer;
    private readonly Func<bool> _isBoardPrepared;
    private readonly TextureRect _background = Look.Picture(Look.Ui(UiNames.BackgroundMatch), default);
    /// <summary>Everything that has to stay in the safe area, in the size of the design.</summary>
    private readonly Control _content = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _title = HudStyle.Outlined(HudStyle.Text(TextSize.Title, HorizontalAlignment.Center), 30);
    private readonly TextureRect _ornament = Look.Picture(Look.Ui(UiNames.Ornament), default);
    /// <summary>From the top to the bottom.</summary>
    private readonly List<PlayerPlate> _plates = [];
    /// <summary>For every plate: 0 is outside the screen and 1 in its place.</summary>
    private float[] _arrived = [];
    private readonly TextureRect _versus = Look.Picture(Look.Ui(UiNames.Versus), default);
    private readonly Label _versusText = HudStyle.Outlined(HudStyle.Text(TextSize.Heading, HorizontalAlignment.Center), 24);
    private readonly Label _starts = HudStyle.Outlined(HudStyle.Text(TextSize.Strong, HorizontalAlignment.Center), 20);
    private CancellationTokenSource? _skip;

    public IntroOverlay(Timeline timeline, ILocalizer localizer, Func<bool> isBoardPrepared) =>
        (_timeline, _localizer, _isBoardPrepared) = (timeline, localizer, isBoardPrepared);

    public override void _Ready()
    {
        Visible = false;
        _background.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        _title.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _title.AddThemeColorOverride("font_color", UiColors.Amber);
        _versusText.AutoTranslateMode = AutoTranslateModeEnum.Always;
        _versusText.Text = "matchview.intro.versus";
        _starts.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        AddChild(_background);
        _background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_content);
        foreach (var part in new Control[] { _title, _ornament, _versus, _starts }) _content.AddChild(part);
        _versus.AddChild(_versusText);
        _versusText.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += Arrange;
        Arrange();
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) _skip?.Cancel();
    }

    /// <param name="players">In the order of turns, the viewer first.</param>
    /// <param name="starting">Who starts, as an index of <paramref name="players"/>.</param>
    public async Task PlayAsync(IReadOnlyList<SeatInfo> players, int starting, CancellationToken cancellation)
    {
        ShowPlayers(players);
        _starts.Text = starting == 0
            ? _localizer.Translate("matchview.intro.you_start")
            : _localizer.Translate("matchview.intro.opponent_starts", players[starting].Name);
        _starts.Modulate = Colors.Transparent;
        _versus.Scale = Vector2.Zero;
        Arrange();
        (Modulate, _content.Modulate) = (Colors.White, Colors.Transparent);
        Visible = true;

        using var skip = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        _skip = skip;
        try
        {
            await ShowAsync(players.Count, starting, skip.Token);
            _skip = null;
            cancellation.ThrowIfCancellationRequested();
            await _timeline.PlayAsync(MatchTuning.IntroLeaveSeconds, t => Modulate = Colors.White with { A = 1 - Mathf.SmoothStep(0, 1, t) }, cancellation);
        }
        finally
        {
            _skip = null;
            if (IsInstanceValid(this)) Visible = false;
        }
    }

    /// <summary>Ends early when the player taps. The caller then still fades the screen out.</summary>
    private async Task ShowAsync(int players, int starting, CancellationToken skip)
    {
        try
        {
            // The background covers the board at once.
            await _timeline.PlayAsync(MatchTuning.IntroAppearSeconds, t => _content.Modulate = Colors.White with { A = t }, skip);
            // Preparing the board holds up single frames. Nothing moves here yet, so the player does not see it.
            await _timeline.WaitUntilAsync(_isBoardPrepared, MatchTuning.IntroPreparationSeconds, skip);

            await SlideInAsync(skip);
            if (players == 2)
                await _timeline.PlayAsync(MatchTuning.IntroVersusSeconds, t => _versus.Scale = Vector2.One * Settle(t, VersusOvershoot), skip);
            await _timeline.WaitAsync(MatchTuning.IntroPauseSeconds, skip);
            await _timeline.PlayAsync(MatchTuning.IntroDimSeconds, t => Dim(starting, Mathf.SmoothStep(0, 1, t)), skip);
            await _timeline.WaitAsync(MatchTuning.IntroResultSeconds, skip);
        }
        catch (OperationCanceledException)
        {
            // Skipped by the player, or the match closed, which the caller checks.
        }
    }

    /// <summary>Two players come at the same time, more of them one after another.</summary>
    private Task SlideInAsync(CancellationToken cancellation)
    {
        var next = _plates.Count == 2 ? 0 : MatchTuning.IntroNextPlayerSeconds;
        var seconds = MatchTuning.IntroSlideSeconds + next * (_plates.Count - 1);
        return _timeline.PlayAsync(seconds, t =>
        {
            for (var i = 0; i < _arrived.Length; i++)
                _arrived[i] = Settle(Mathf.Clamp((float)((t * seconds - i * next) / MatchTuning.IntroSlideSeconds), 0, 1), Overshoot);
            Arrange();
        }, cancellation);
    }

    /// <summary>From 0 to 1, fast at first, a little beyond 1 and back.</summary>
    private static float Settle(float t, float overshoot) => 1 + (overshoot + 1) * Mathf.Pow(t - 1, 3) + overshoot * Mathf.Pow(t - 1, 2);

    private void ShowPlayers(IReadOnlyList<SeatInfo> players)
    {
        foreach (var old in _plates) old.QueueFree();
        _plates.Clear();
        var duel = players.Count == 2;
        _title.Text = duel ? "matchview.intro.title" : "matchview.intro.title_many";
        _versus.Visible = duel;
        foreach (var player in players)
        {
            var plate = new PlayerPlate(player, large: duel, mirrored: duel && !player.Style.IsOwn);
            _content.AddChild(plate);
            _plates.Add(plate);
        }
        _arrived = new float[players.Count];
        // The sign lies over both plates.
        _content.MoveChild(_versus, -1);
    }

    /// <summary>Everyone but the player who starts gets darker together, and the text says who it is.</summary>
    private void Dim(int starting, float progress)
    {
        for (var i = 0; i < _plates.Count; i++) if (i != starting) _plates[i].Modulate = Colors.White.Lerp(Unlit, progress);
        _starts.Modulate = Colors.White with { A = progress };
    }

    /// <summary>The overlay covers the whole screen, and its parent is the area safe for texts.</summary>
    private void Arrange()
    {
        var safe = GetParent<Control>().Size;
        var scale = Mathf.Min(1, Mathf.Min(safe.X / DesignWidth, safe.Y / Short));
        var tallness = Mathf.Clamp((safe.Y - Short) / (Tall - Short), 0, 1);
        float At(float onTall, float onShort) => Mathf.Lerp(onShort, onTall, tallness);

        _content.Scale = Vector2.One * scale;
        _content.Position = new Vector2((safe.X - DesignWidth * scale) / 2, Mathf.Max(0, safe.Y - Tall) / 2) - new Vector2(OffsetLeft, OffsetTop);

        var title = At(250, 130);
        Place(_title, title - 16, 1040, 150);
        Place(_ornament, title + 168, 680, 34);
        float end;
        if (_plates.Count == 2)
        {
            // The opponent is on top, as on the board.
            var (plate, gap, sign) = (At(244, 224), At(120, 110), At(210, 190));
            var enemy = At(780, 480);
            Place(_plates[1], enemy, PlayerPlate.Width, plate);
            Place(_plates[0], enemy + plate + gap, PlayerPlate.Width, plate);
            Place(_versus, enemy + plate + (gap - sign) / 2, sign, sign);
            _versus.PivotOffset = _versus.Size / 2;
            end = enemy + 2 * plate + gap + At(110, 80);
        }
        else
        {
            const float plate = 156, gap = 28;
            var top = At(700, 450);
            for (var i = 0; i < _plates.Count; i++) Place(_plates[i], top + i * (plate + gap), PlayerPlate.Width, plate);
            end = top + _plates.Count * (plate + gap) + At(90, 60);
        }
        Place(_starts, end, 1000, 90);

        // From the edge of the screen, which can be wider than the design. In a duel the player comes from the left and the opponent from the right.
        var away = (Size.X / scale + PlayerPlate.Width) / 2;
        for (var i = 0; i < _plates.Count; i++)
            _plates[i].Position += new Vector2((_plates.Count == 2 && i == 1 ? 1 : -1) * away * (1 - _arrived[i]), 0);
    }

    private static void Place(Control part, float top, float width, float height)
    {
        part.Position = new Vector2((DesignWidth - width) / 2, top);
        part.Size = new Vector2(width, height);
    }
}
