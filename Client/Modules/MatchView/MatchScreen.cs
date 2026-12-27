using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.MatchView.Hud;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView;

/// <summary>Root of the match screen. Joins the session, the board and the panels, and passes taps on the board to them.</summary>
internal sealed partial class MatchScreen : Control, IScreen, IBackButtonHandler
{
    /// <summary>A finger that moved less than this has only tapped.</summary>
    private const float DragDistance = 24;
    private const float WheelFactor = 1.15f;

    private readonly Timeline _timeline = new();
    private readonly TurnInput _input = new();
    private MatchSession _session = null!;
    private IServiceProvider _services = null!;
    private readonly BoardZoom _zoom = new();
    private readonly Dictionary<int, Vector2> _touches = [];
    /// <summary>Where the finger or the mouse went down, <c>null</c> when it can no longer be a tap.</summary>
    private Vector2? _tap;
    private (Vector2, float, float) _framed;

    public BoardStage Stage { get; private set; } = null!;
    public MatchHud Hud { get; private set; } = null!;

    /// <summary>Lets tests play a match faster than real time.</summary>
    public Timeline Timeline => _timeline;

    public void Initialize(IServiceProvider services)
    {
        // Missing services should stop the screen here, where App can show an error.
        services.GetRequiredService<IMatchClient>();
        _services = services;
    }

    public override void _Ready()
    {
        Stage = new BoardStage(_timeline);
        AddChild(Stage);
        var music = new MatchMusic();
        AddChild(music);
        Hud = new MatchHud(_services.GetRequiredService<ILocalizer>(), _timeline, _input, _services.GetService<ISettingsStore>(), Now, () => Stage.IsPrepared);
        AddChild(Hud);
        Hud.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var settings = _services.GetService<ISettingsStore>();
        var navigator = _services.GetRequiredService<IScreenNavigator>();
        _session = new MatchSession(
            _services.GetRequiredService<IMatchClient>(),
            _services.GetService<ILoadoutClient>(),
            _services.GetRequiredService<IClientEventBus>(),
            Stage, Hud, () => navigator.Show(ScreenId.Home), () => settings?.Current.AutoMove == true, Now);

        Hud.ActionChosen += action => Run(_session.SubmitAsync(action));
        Hud.SelectionChanged += () => Stage.ShowMarks(_input);
        Hud.PresenceConfirmed += () => Run(_session.ConfirmPresenceAsync());
        Hud.ReturnTimePassed += () => Run(_session.CheckStillActiveAsync());
        Hud.DieThrown += Stage.PlayDiceSound;
        Hud.RetryPressed += () => Run(_session.EnterAsync());
        Hud.WholeBoardPressed += () => { _zoom.Reset(); ShowZoom(); };
        Hud.FinishConfirmed += () => Run(_session.FinishAsync());
        Hud.LeaveConfirmed += () => Run(_session.LeaveAsync());
        Hud.Ended += music.Leave;
        Hud.EndingSkipped += _session.SkipEnding;
        Hud.Left += () => navigator.Show(ScreenId.Home);
        Run(_session.StartAsync());
    }

    /// <summary>Never leaves the match by itself, so the player cannot do it by accident.</summary>
    public bool HandleBackButton()
    {
        Hud.PressBack();
        return true;
    }

    public override void _Process(double delta)
    {
        _timeline.Advance(delta);

        // The panels get their size from the layout, which may change at any time, e.g. with the safe area.
        var (top, bottom) = Hud.FreeArea;
        var frame = (GetViewportRect().Size, top, bottom);
        if (frame == _framed) return;
        _framed = frame;
        Stage.Frame(frame.Size, top, bottom);
        _zoom.SetArea(new Rect2(0, top, frame.Size.X, bottom - top), Hud.BoardLift);
        ShowZoom();
    }

    public override void _ExitTree() => _session.Dispose();

    public BoardZoom Zoom => _zoom;

    /// <summary>
    /// Touches of the board, which no panel has taken. One finger or the mouse taps and moves the board,
    /// two fingers or the wheel change its size.
    /// </summary>
    public override void _GuiInput(InputEvent input)
    {
        var toScreen = GetGlobalTransform();
        switch (input)
        {
            // The first finger also arrives as the mouse.
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } click:
                var point = toScreen * click.Position;
                if (click.Pressed) _tap = point;
                else if (_tap is not null)
                {
                    _tap = null;
                    TapBoard(point);
                }
                break;

            case InputEventMouseMotion motion when motion.ButtonMask.HasFlag(MouseButtonMask.Left) && _touches.Count < 2:
                if (_tap is { } start && start.DistanceTo(toScreen * motion.Position) < DragDistance) break;
                _tap = null;
                _zoom.Move(motion.Relative);
                ShowZoom();
                break;

            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                _zoom.ZoomAt(toScreen * wheel.Position, wheel.ButtonIndex == MouseButton.WheelUp ? WheelFactor : 1 / WheelFactor);
                ShowZoom();
                break;

            case InputEventScreenTouch touch:
                if (touch.Pressed) _touches[touch.Index] = toScreen * touch.Position;
                else _touches.Remove(touch.Index);
                if (_touches.Count > 1) _tap = null;
                break;

            case InputEventScreenDrag drag when _touches.ContainsKey(drag.Index):
                var before = Fingers();
                _touches[drag.Index] = toScreen * drag.Position;
                if (before is not { } from || Fingers() is not { } to) break;
                _zoom.Pinch(from, to);
                ShowZoom();
                break;
        }
    }

    public void TapBoard(Vector2 screen)
    {
        var destination = Stage.PawnAt(screen) is null && _input.ActiveSeat is { } seat ? Stage.DestinationAt(screen, seat) : null;
        if (Stage.PawnAt(screen) is { } pawn) Hud.Choose(_input.TapPawn(pawn));
        else if (destination is { } location) Hud.Choose(_input.TapTile(location));
        else
        {
            _input.ClearSelection();
            Hud.Choose(null);
        }
    }

    private (Vector2, Vector2)? Fingers() => _touches.Values.ToArray() is [var a, var b, ..] ? (a, b) : null;

    public void ShowZoom()
    {
        Stage.Look(_zoom);
        Hud.ShowZoomed(_zoom.IsChanged);
    }

    private static long Now() => (long)Time.GetTicksMsec();

    private static async void Run(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // The screen was closed.
        }
        catch (Exception exception)
        {
            GD.PushError($"The match screen failed: {exception}");
        }
    }
}
