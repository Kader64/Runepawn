using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.MatchView.Hud;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.MatchView;

/// <summary>Root of the match screen. Joins the session, the board and the panels, and passes taps on the board to them.</summary>
internal sealed partial class MatchScreen : Control, IScreen
{
    private readonly Timeline _timeline = new();
    private readonly TurnInput _input = new();
    private MatchSession _session = null!;
    private IServiceProvider _services = null!;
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
        var portraits = new PortraitStudio();
        AddChild(portraits);
        Stage = new BoardStage(_timeline);
        AddChild(Stage);
        Hud = new MatchHud(_services.GetRequiredService<ILocalizer>(), _timeline, portraits, _input, Now);
        AddChild(Hud);
        Hud.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var navigator = _services.GetRequiredService<IScreenNavigator>();
        _session = new MatchSession(
            _services.GetRequiredService<IMatchClient>(),
            _services.GetService<ILoadoutClient>(),
            _services.GetRequiredService<IClientEventBus>(),
            Stage, Hud, () => navigator.Show(ScreenId.Home), Now);

        Hud.ActionChosen += action => Run(_session.SubmitAsync(action));
        Hud.SelectionChanged += () => Stage.ShowMarks(_input);
        Hud.PresenceConfirmed += () => Run(_session.ConfirmPresenceAsync());
        Hud.RetryPressed += () => Run(_session.EnterAsync());
        Hud.Left += () => navigator.Show(ScreenId.Home);
        Run(_session.StartAsync());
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
    }

    public override void _ExitTree() => _session.Dispose();

    /// <summary>Taps that no panel has taken.</summary>
    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } tap) return;
        TapBoard(GetGlobalTransform() * tap.Position);
    }

    public void TapBoard(Vector2 screen)
    {
        if (_input.Roll is { } roll && Stage.IsDiceAt(screen))
        {
            Hud.Choose(roll);
            return;
        }

        var destination = Stage.PawnAt(screen) is null && _input.ActiveSeat is { } seat ? Stage.DestinationAt(screen, seat) : null;
        if (Stage.PawnAt(screen) is { } pawn) Hud.Choose(_input.TapPawn(pawn));
        else if (destination is { } location) Hud.Choose(_input.TapTile(location));
        else
        {
            _input.ClearSelection();
            Hud.Choose(null);
        }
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
