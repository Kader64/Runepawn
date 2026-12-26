using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.MatchView;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>
/// Plays the recorded match without a server, to look at the screen while working on it:
/// <c>godot --path Client res://Tests/MatchView/match_demo.tscn -- --at=40 --screenshot=/tmp/a.png</c>.
/// Arguments: <c>seat</c> (0 or 1), <c>players</c> (3 or 4, seen from seat 1), <c>at</c> (message to start from), <c>play</c> (how many messages to play after it), <c>pace</c> (seconds between them, 1.5 unless given),
/// <c>select</c> (slot of the viewer's pawn), <c>use</c>, <c>zoom</c> (e.g. 2), <c>cutout</c> and <c>bar</c> (unsafe pixels at the top and the bottom),
/// <c>round</c> (with the usual limit), <c>stacks</c> (what every pawn on the track has collected; they also have effects, and 0 leaves only these), <c>effects</c> (some players have effects waiting), <c>show</c> (effects: the list of effects of all kinds, next: the round after <c>round</c>, limit, warning, bot, away, last, offline, problem, won, bot_won, lost, menu, leave, and for four players: away4, last4, found, finished, place1 to place4), <c>lang</c>, <c>wait</c> (seconds), <c>screenshot</c>.
/// </summary>
internal sealed partial class MatchDemo : Control, IScreenNavigator
{
    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));

    public ScreenId Current => ScreenId.Match;
    public void Show(ScreenId screen) => GetTree().Quit();
    public void MountTab(ScreenId screen, string containerNodePath) => throw new NotSupportedException();

    public override async void _Ready()
    {
        try
        {
            await RunAsync();
        }
        catch (Exception exception)
        {
            GD.PushError(exception.ToString());
            GetTree().Quit(1);
        }
    }

    public override void _Process(double delta) => _events.Pump();

    private async Task RunAsync()
    {
        var players = Number("players", 2);
        var seat = Number("seat", players == 2 ? 0 : 1);
        var messages = RecordedMatch.Load(ProjectSettings.GlobalizePath("res://Tests/MatchView"), seat, players);
        var first = (MatchSnapshot)messages[0];
        var at = Number("at", 0);
        var start = at > 0 && messages[at] is MatchUpdate update
            ? first with { View = update.View, Prompt = update.Prompt, LastEventNumber = update.FirstEventNumber + update.Events.Count - 1 }
            : first;
        if (CommandLine.Value("round") is { } round)
            start = start with { View = start.View with { Round = round.ToInt(), LastRound = players == 2 ? 60 : 75 } };

        if (CommandLine.Value("effects") is not null)
            start = start with { View = start.View with { Seats = [.. start.View.Seats.Select(s => s.Seat % 2 == 1 ? s with { WaitingEffects = [StatusEffects.Speed, StatusEffects.Shield] } : s)] } };

        if (CommandLine.Value("stacks")?.ToInt() is { } stacks)
            start = start with { View = start.View with { Seats = [.. start.View.Seats.Select(s => s with { Pawns = [.. s.Pawns.Select(p => p.Location.Zone != PawnZone.Track ? p : p with
            {
                Stacks = stacks, MaxStacks = 3, Effects = p.Pawn.Slot switch
                {
                    0 => [new(StatusEffects.ExtraRoll, null, p.Pawn), new(StatusEffects.Poison, 4, p.Pawn)],
                    1 => [new(StatusEffects.ExtraRoll, 3, p.Pawn), new(StatusEffects.Bleeding, 3, p.Pawn)],
                    2 => [new(StatusEffects.Slowed, 1, p.Pawn)],
                    _ => [new(StatusEffects.Shield, 1, p.Pawn), new(StatusEffects.Speed, 1, p.Pawn) { Power = 3 }],
                },
            })] })] } };

        var server = new FakeMatchServer
        {
            Active = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(first.Match)),
            OnJoin = () => _events.Publish(start),
        };
        var localizer = new Localizer();
        // Every module that is present, because the names of pawns come from LoadoutView.
        localizer.Load(DirAccess.GetDirectoriesAt("res://Modules").Select(m => $"res://Modules/{m}/Translations")
            .Where(folder => FileAccess.FileExists(folder + "/pl.json")).Append("res://App/Translations").Append("res://Ui/Translations"));
        Localizer.Use(CommandLine.Value("lang") == "pl" ? Language.Polish : Language.English);

        var screen = GD.Load<PackedScene>("res://Modules/MatchView/MatchScreen.tscn").Instantiate<MatchScreen>();
        screen.Initialize(new ServiceCollection()
            .AddSingleton<IClientEventBus>(_events)
            .AddSingleton<IScreenNavigator>(this)
            .AddSingleton<ILocalizer>(localizer)
            .AddSingleton<IMatchClient>(server)
            .AddSingleton<ILoadoutClient>(server)
            .AddSingleton<ISettingsStore>(new FakeSettings())
            .BuildServiceProvider());
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // App keeps the screens away from the camera hole and the gesture bar.
        (screen.OffsetTop, screen.OffsetBottom) = (Number("cutout", 0), -Number("bar", 0));

        foreach (var message in messages.Skip(at + 1).Take(Number("play", CommandLine.Value("screenshot") is null ? int.MaxValue : 0)))
        {
            _events.Publish(message);
            if (CommandLine.Value("screenshot") is null) await Seconds(CommandLine.Value("pace")?.ToFloat() ?? 1.5);
        }

        var match = first.Match;
        switch (CommandLine.Value("show"))
        {
            case "warning": _events.Publish(new InactivityWarning(match, 24_000)); break;
            case "bot": _events.Publish(new SeatControlChanged(match, seat, SeatController.Bot, 105_000)); break;
            case "away": _events.Publish(new SeatControlChanged(match, 1 - seat, SeatController.Bot, 105_000)); break;
            case "offline": _events.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting)); break;
            case "problem": screen.Hud.ShowProblem(MatchProblem.LoadFailed, ErrorCode.NoConnection); break;
            case "menu": screen.Hud.PressBack(); break;
            case "leave":
                screen.Hud.PressBack();
                screen.Hud.Menu.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Single(b => b.Text == "matchview.menu.leave").EmitSignal(BaseButton.SignalName.Pressed);
                break;
            case "found":
                FourPlayers.Show(screen.Hud, viewer: 0, finished: []);
                _ = screen.Hud.ShowIntroAsync(3, default);
                break;
            case "last": _events.Publish(new SeatControlChanged(match, 1 - seat, SeatController.Bot)); break;
            case "last4":
                FourPlayers.Show(screen.Hud, viewer: 0, finished: []);
                foreach (var other in new[] { 1, 2, 3 }) screen.Hud.ShowController(other, SeatController.Bot, null);
                break;
            // One of them may still return, and another one is out of the match.
            case "away4":
                FourPlayers.Show(screen.Hud, viewer: 0, finished: []);
                screen.Hud.ShowController(1, SeatController.Bot, 105_000);
                screen.Hud.ShowController(3, SeatController.Bot, null);
                break;
            case "finished": FourPlayers.Show(screen.Hud, viewer: 0, finished: [1, 0]); break;
            case ['p', 'l', 'a', 'c', 'e', var place]:
                List<int> places = [3, 1, 2];
                places.Insert(place - '1', 0);
                FourPlayers.Show(screen.Hud, viewer: 0, finished: places[..3]);
                screen.Hud.ShowResult(places, MatchEndReason.AllPawnsHome);
                break;
            // Kinds that the rules do not have yet, to see that the banner and the list have room for them.
            case "effects":
                screen.Hud.Own!.ShowEffects([new(StatusEffects.Speed, 2), new(StatusEffects.Shield), new(StatusEffects.Poison, 3, PawnTypes.Trapper), new(StatusEffects.Renewal)]);
                foreach (var banner in screen.Hud.Opponents.Panels.Values)
                    banner.ShowEffects([new(StatusEffects.Speed, 2), new(StatusEffects.Shield, null, PawnTypes.Wizard), new(StatusEffects.Renewal), new(StatusEffects.Poison, 3)]);
                screen.Hud.OpenEffects(seat);
                break;
            case "next": screen.Hud.ShowRound(start.View.Round + 1); break;
            case "limit":
                _events.Publish(new MatchEnded(match, [.. start.View.Seats.OrderByDescending(s => s.Pawns.Sum(p => p.Steps ?? -1)).Select(s => s.Seat)], MatchEndReason.RoundLimit));
                break;
            case "bot_won":
                _events.Publish(new SeatControlChanged(match, seat, SeatController.Bot));
                _events.Publish(new MatchEnded(match, [seat, 1 - seat], MatchEndReason.AllPawnsHome));
                break;
            case "won": _events.Publish(new MatchEnded(match, [seat, 1 - seat], MatchEndReason.AllPawnsHome)); break;
            case "lost": _events.Publish(new MatchEnded(match, [1 - seat, seat], MatchEndReason.AllPawnsHome)); break;
        }

        if (CommandLine.Value("screenshot") is not { } path) return;
        await Seconds(0.3);
        if (CommandLine.Value("select") is { } slot) screen.TapBoard(screen.Stage.ScreenPosition(new PawnRef(seat, slot.ToInt())));
        if (CommandLine.Value("use") is not null) screen.Hud.UseSelected();
        if (CommandLine.Value("zoom")?.ToFloat() is { } zoom)
        {
            screen.Zoom.ZoomAt(new Vector2(300, 900), zoom);
            screen.ShowZoom();
        }
        await Seconds(CommandLine.Value("wait")?.ToFloat() ?? 0.7);
        GetViewport().GetTexture().GetImage().SavePng(path);
        GetTree().Quit();
    }

    private async Task Seconds(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static int Number(string name, int fallback) => CommandLine.Value(name)?.ToInt() ?? fallback;
}
