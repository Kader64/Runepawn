using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView.Hud;

/// <summary>
/// The whole screen before a match: all players, then the draw of who starts. A tap skips it.
/// The design exists for a tall and for a short screen, and heights between them are interpolated.
/// </summary>
internal sealed partial class IntroOverlay : Control
{
    private const float DesignWidth = 1080, Tall = 2400, Short = 1720;
    /// <summary>How fast a plate gets its light. The change is soft, so that nothing flickers.</summary>
    private const float LightSpeed = 16;
    /// <summary>The sound of the player on whom the light stops is higher.</summary>
    private const float LastPitch = 1.35f;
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
    private readonly TextureRect _versus = Look.Picture(Look.Ui(UiNames.Versus), default);
    private readonly Label _versusText = HudStyle.Outlined(HudStyle.Text(TextSize.Heading, HorizontalAlignment.Center), 24);
    private readonly Label _starts = HudStyle.Outlined(HudStyle.Text(TextSize.Strong, HorizontalAlignment.Center), 20);
    private readonly AudioStreamPlayer _sound = new() { Name = "DrawSound", Bus = AudioBuses.Effects, MaxPolyphony = 3 };
    private CancellationTokenSource? _skip;
    /// <summary>Who has the light. <c>null</c> while all have it.</summary>
    private int? _lit;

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
        var sound = $"{AssetFolders.Sounds}{SoundNames.DrawLight}.wav";
        if (ResourceLoader.Exists(sound)) _sound.Stream = GD.Load<AudioStream>(sound);
        AddChild(_sound);
        Resized += Arrange;
        Arrange();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        for (var i = 0; i < _plates.Count; i++) _plates[i].Modulate = _plates[i].Modulate.Lerp(LightOf(i), 1 - Mathf.Exp(-LightSpeed * (float)delta));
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
        _starts.Text = "";
        Arrange();
        _lit = null;
        Visible = true;

        using var skip = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        _skip = skip;
        try
        {
            await _timeline.PlayAsync(MatchTuning.IntroBannerSeconds, t =>
                Modulate = Colors.White with { A = Mathf.Min(1, t * 5) }, skip.Token);
            // Preparing the board holds up single frames. Nothing moves here yet, so the player does not see it.
            await _timeline.WaitUntilAsync(_isBoardPrepared, MatchTuning.IntroPreparationSeconds, skip.Token);

            await DrawAsync(players.Count, starting, skip.Token);

            _starts.Text = starting == 0
                ? _localizer.Translate("matchview.intro.you_start")
                : _localizer.Translate("matchview.intro.opponent_starts", players[starting].Name);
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

    private Task DrawAsync(int players, int starting, CancellationToken cancellation)
    {
        _starts.Text = _localizer.Translate("matchview.intro.draw");
        var last = -1;
        return _timeline.PlayAsync(MatchTuning.IntroDrawSeconds, t =>
        {
            var jump = StartingDraw.JumpAt(t);
            if (jump == last) return;
            last = jump;
            _lit = StartingDraw.PlayerAt(jump, players, starting);
            _sound.PitchScale = jump == StartingDraw.Jumps ? LastPitch : 1;
            _sound.Play();
        }, cancellation);
    }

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
        // The sign lies over both plates.
        _content.MoveChild(_versus, -1);
    }

    /// <summary>Everyone but the player with the light is dark.</summary>
    private Color LightOf(int player) => _lit is null || _lit == player ? Colors.White : Unlit;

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
    }

    private static void Place(Control part, float top, float width, float height)
    {
        part.Position = new Vector2((DesignWidth - width) / 2, top);
        part.Size = new Vector2(width, height);
    }
}
