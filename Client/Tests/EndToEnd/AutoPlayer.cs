using System.Reflection;
using Godot;
using Runepawn.Client.App;
using Runepawn.Client.LoadoutView;
using Runepawn.Client.MatchView;
using Runepawn.Client.MatchView.Hud;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.EndToEnd;

/// <summary>
/// Runs the whole game against a real server and plays one match with clicks on the screen, from the guest login to the result:
/// <c>godot --path Client res://Tests/EndToEnd/auto_player.tscn -- --server-url=http://localhost:8080 --label=a --shots=/tmp/a</c>.
/// A match needs one for each person, with different <c>XDG_DATA_HOME</c> folders, because the account is kept there.
/// Exits with 0 after the result, with 1 when a click did something else than intended or the time ran out.
/// Arguments: <c>label</c>, <c>shots</c> (folder for pictures), <c>lang</c>, <c>idle-from</c> (turn number from which the player does nothing),
/// <c>idle-seconds</c>, <c>sleep-seconds</c> (the game stands still at the start of the idle time, like an app in the background),
/// <c>mode</c> (<c>duel</c>, <c>four</c> or <c>bots</c>), <c>bots</c> (how many), <c>leave-from</c> (turn number from which the player leaves through the menu),
/// <c>leave-finished</c> (leaves after getting a place instead of watching the others),
/// <c>pawns</c> (comma-separated IDs to put into the first slots, instead of one random pawn), <c>limit</c> (minutes).
/// </summary>
internal sealed partial class AutoPlayer : Control
{
    private readonly HashSet<string> _shotNames = [];
    private readonly Dictionary<string, int> _effects = [];
    private readonly Dictionary<string, int> _sounds = [];
    private readonly RandomNumberGenerator _random = new();
    private Main _main = null!;
    private MatchScreen? _match;
    private GameAction? _chosen;
    private int _turn;
    private int _problems;
    private ulong? _idleSince;
    private bool _loadoutChanged;
    private bool _modeChosen;

    public override void _Ready() => _ = RunAsync();

    private async Task RunAsync()
    {
        try
        {
            _main = GD.Load<PackedScene>("res://App/Main.tscn").Instantiate<Main>();
            AddChild(_main);
            _main.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            Localizer.Use(CommandLine.Value("lang") == "en" ? Language.English : Language.Polish);
            Listen(Field<ClientEventBus>(_main, "_events"));

            var limit = Time.GetTicksMsec() + (ulong)(CommandLine.Value("limit")?.ToInt() ?? 40) * 60_000;
            while (Time.GetTicksMsec() < limit)
            {
                await Seconds(0.2);
                if (await StepAsync()) break;
            }
            if (Time.GetTicksMsec() >= limit) Problem("The time ran out.");
        }
        catch (Exception exception)
        {
            Problem(exception.ToString());
        }

        Log("effects " + string.Join(", ", _effects.OrderBy(e => e.Key).Select(e => $"{e.Key} {e.Value}")));
        Log("sounds " + string.Join(", ", _sounds.OrderBy(e => e.Key).Select(e => $"{e.Key} {e.Value}")));
        Log($"finished with {_problems} problems");
        GetTree().Quit(_problems == 0 ? 0 : 1);
    }

    /// <summary>Does the next thing a player would do. Returns true after the match.</summary>
    private async Task<bool> StepAsync()
    {
        if (Shown<Button>("Retry") is { Disabled: false } retry && _main.FindChild("Bar", owned: false) is not null)
        {
            await ShotAsync("loading-error");
            await Seconds(2);
            await ClickAsync(retry);
        }
        else if (Shown<Button>("Guest") is { Disabled: false } guest)
        {
            await ShotAsync(Shown<Label>("Error")?.Text is null or "" ? "login" : "login-error");
            await ClickAsync(guest);
            await Seconds(1);
        }
        else if (Find<MatchScreen>(_main) is { } match) return await StepInMatchAsync(match);
        else if (!_loadoutChanged && Shown<Button>("LoadoutTab") is { } tab)
        {
            await Seconds(1);
            await ShotAsync("home");
            await ClickAsync(tab);
            await Seconds(1.5);
            await ChangeLoadoutAsync();
            await ClickAsync(Shown<Button>("BattleTab")!);
            await Seconds(1);
        }
        else if (!_modeChosen && CommandLine.Value("mode") is { } mode && Shown<Button>("Mode") is { } modeCard)
        {
            _modeChosen = true;
            await ClickAsync(modeCard);
            await Seconds(0.5);
            await ClickAsync(Shown<Button>(mode)!);
            await Seconds(0.3);
            if (CommandLine.Value("bots") is { } bots) await ClickAsync(Shown<Button>($"Bots{bots}")!);
            await Seconds(0.3);
            await ShotAsync("modes");
            await ClickAsync(Shown<Button>("ChooseMode")!);
            await Seconds(0.5);
            await ShotAsync("home-mode");
        }
        else if (Shown<Button>("Play") is { } play && Shown<Control>("SearchOverlay") is null)
        {
            if (Shown<Label>("Error") is { Text: not "" }) await ShotAsync("search-error");
            await ClickAsync(play);
            await Seconds(1);
            await ShotAsync("search");
            // Later the overlay shows who else is waiting.
            await Seconds(2);
            if (Shown<Control>("SearchOverlay") is not null) await ShotAsync("search-waiting");
        }
        return false;
    }

    /// <summary>Puts the pawns from the arguments into the first slots, or a random pawn into a random slot.</summary>
    private async Task ChangeLoadoutAsync()
    {
        _loadoutChanged = true;
        var screen = Find<LoadoutScreen>(_main)!;
        var editor = Field<LoadoutEditor>(screen, "_editor");
        for (var i = 0; i < 20 && !editor.IsLoaded; i++) await Seconds(0.5);
        await ShotAsync("loadout");

        var pawns = editor.Pawns;
        if (CommandLine.Value("pawns") is { } wanted)
        {
            var ids = wanted.Split(',');
            for (var slot = 0; slot < ids.Length; slot++)
            {
                var index = Enumerable.Range(0, pawns.Count).First(i => pawns[i].Id.ToString() == ids[slot]);
                if (editor.SlotOf(pawns[index].Id) < 0) await PutAsync(screen, editor, index, slot);
            }
        }
        else
        {
            var choices = Enumerable.Range(0, pawns.Count).Where(i => editor.Owns(pawns[i].Id) && editor.SlotOf(pawns[i].Id) < 0).ToList();
            // A new account owns only the pawns of its loadout.
            if (choices.Count > 0) await PutAsync(screen, editor, choices[_random.RandiRange(0, choices.Count - 1)], _random.RandiRange(0, LoadoutEditor.SlotCount - 1));
        }
        Log($"loadout {string.Join(", ", editor.Slots)}");
        await ShotAsync("loadout-saved");
    }

    private async Task PutAsync(LoadoutScreen screen, LoadoutEditor editor, int outside, int slot)
    {
        var pawns = editor.Pawns;
        var card = (Control)screen.GetNode("%PawnGrid").GetChild(outside);
        screen.GetNode<ScrollContainer>("%Content").EnsureControlVisible(card);
        await Seconds(0.2);
        await ClickAsync(card);
        await Seconds(0.5);
        await ShotAsync("loadout-details");
        await ClickAsync(Shown<Button>("Action")!);
        await Seconds(0.6);
        await ClickAsync((Control)screen.GetNode("%Case/%Places").GetChild(slot));
        for (var i = 0; i < 20 && editor.SaveState != SaveState.Saved; i++) await Seconds(0.5);
        Check(editor.SaveState == SaveState.Saved && editor.SlotOf(pawns[outside].Id) == slot, "The loadout was not saved.");
    }

    private async Task<bool> StepInMatchAsync(MatchScreen match)
    {
        if (_match != match)
        {
            _match = match;
            match.Hud.ActionChosen += action => _chosen = action;
            Field<Node3D>(match.Stage, "_effects").ChildEnteredTree += OnEffect;
            await Seconds(0.6);
            await ShotAsync("intro");
        }

        if (match.Hud.Result.Visible)
        {
            await Seconds(1);
            await ShotAsync("result");
            Log($"result: won {match.Hud.Result.IsWon}");
            await ClickAsync(Field<Button>(match.Hud.Result, "_menu"));
            for (var i = 0; i < 20 && Shown<Button>("Play") is null; i++) await Seconds(0.5);
            Check(Shown<Button>("Play") is not null, "The menu did not open after the match.");
            await ShotAsync("home-after");
            return true;
        }

        if (match.Hud.Finished.Visible)
        {
            await Seconds(0.5);
            var leaves = CommandLine.Value("leave-finished") is not null;
            Log($"finished early, {(leaves ? "leaving" : "watching the others")}");
            await ShotAsync("finished-early");
            await ClickAsync(ButtonIn(match.Hud.Finished, leaves ? "matchview.menu.leave" : "matchview.finished.watch"));
            await Seconds(0.5);
            if (leaves) return await CheckLeftAsync(penalty: false);
            Check(!match.Hud.Finished.Visible, "The window about the place did not close.");
            return false;
        }

        if (CommandLine.Value("leave-from")?.ToInt() is { } leaveFrom && _turn >= leaveFrom)
        {
            Log("leaving through the menu");
            await ClickAsync(match.Hud.OpenMenu);
            await Seconds(0.5);
            await ShotAsync("menu");
            await ClickAsync(ButtonIn(match.Hud.Menu, "matchview.menu.leave"));
            await Seconds(0.5);
            await ShotAsync("leave");
            await ClickAsync(ButtonIn(match.Hud.Leave, "matchview.leave.confirm"));
            return await CheckLeftAsync(penalty: CommandLine.Value("mode") != "bots");
        }

        if (IsIdle())
        {
            if (match.Hud.IsWarningVisible) await ShotAsync("warning");
            return false;
        }
        if (match.Hud.IsWarningVisible)
        {
            Log("touching the screen to return");
            await ClickAsync(Field<Control>(match.Hud, "_warning"));
            await Seconds(1);
            Check(!match.Hud.IsWarningVisible, "The warning did not disappear.");
            return false;
        }

        var input = Field<TurnInput>(match, "_input");
        if (input.LegalActions.Count > 0) await ActAsync(match, input, Choose(input.LegalActions));
        return false;
    }

    /// <summary>The way back to the main menu after leaving a match that goes on.</summary>
    private async Task<bool> CheckLeftAsync(bool penalty)
    {
        for (var i = 0; i < 20 && Shown<Control>("BattleTab") is null; i++) await Seconds(0.5);
        await Seconds(1.5);
        await ShotAsync("home-after");
        Check(Shown<Control>("BattleTab") is not null, "The menu did not open after leaving.");
        Check(Shown<Control>("Block") is not null == penalty, penalty ? "There is no penalty for leaving." : "There is a penalty for leaving.");
        return true;
    }

    private static Button ButtonIn(Node window, string text) =>
        window.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Single(b => b.Text == text);

    private bool IsIdle()
    {
        if (CommandLine.Value("idle-from")?.ToInt() is not { } from || _turn < from) return false;
        if (_idleSince is null)
        {
            _idleSince = Time.GetTicksMsec();
            // The network threads keep running, as they do on Android until the system freezes the whole process.
            if (CommandLine.Value("sleep-seconds")?.ToInt() is { } sleep) Thread.Sleep(sleep * 1000);
        }
        return Time.GetTicksMsec() - _idleSince < (ulong)(CommandLine.Value("idle-seconds")?.ToInt() ?? 90) * 1000;
    }

    /// <summary>Uses abilities often, so that a match shows as many of them as possible.</summary>
    private GameAction Choose(IReadOnlyList<LegalAction> legal)
    {
        var abilities = legal.Where(a => a.Action is UseAbility).ToList();
        if (abilities.Count > 0 && _random.Randf() < 0.35f) return Random(abilities).Action;
        if (legal.FirstOrDefault(a => a.Action is RerollDice) is { } reroll && _random.Randf() < 0.15f) return reroll.Action;
        if (legal.FirstOrDefault(a => a.Action is CurePawn) is { } cure) return cure.Action;
        if (legal.FirstOrDefault(a => a.Action is MovePawn && a.Captures.Count > 0) is { } capture) return capture.Action;
        var moves = legal.Where(a => a.Action is MovePawn).ToList();
        if (moves.Count > 0) return Random(moves).Action;
        return legal.FirstOrDefault(a => a.Action is RollDice or EndTurn)?.Action ?? legal[0].Action;
    }

    private async Task ActAsync(MatchScreen match, TurnInput input, GameAction action)
    {
        _chosen = null;
        var hud = match.Hud;
        switch (action)
        {
            case RollDice:
                await ClickAsync(hud.Slot.Roll);
                break;
            case EndTurn:
                await ClickAsync(hud.Slot.EndTurn);
                break;
            case RerollDice:
                await ShotAsync("reroll-offer");
                await ClickAsync(hud.Commander!);
                break;
            case MovePawn move:
                await ShotAsync("choose-move");
                await ClickAsync(match.Stage.ScreenPosition(move.Pawn));
                if (_chosen is null && input.Selected == move.Pawn) await ClickAsync(CardButton("_move"));
                break;
            case CurePawn cure:
                await ClickAsync(match.Stage.ScreenPosition(cure.Pawn));
                await ShotAsync("cure");
                if (_chosen is null) await ClickAsync(CardButton("_cure"));
                break;
            case UseAbility use:
                await ClickAsync(hud.Cards.Of(use.Pawn));
                await ShotAsync($"card-{TypeOf(match, use.Pawn)}");
                await ClickAsync(CardButton("_use"));
                if (use.Target is { } target)
                {
                    await ShotAsync($"target-{TypeOf(match, use.Pawn)}");
                    await ClickAsync(match.Stage.ScreenPosition(target));
                }
                break;
        }

        // The turn may have ended in the meantime, e.g. when the time ran out.
        if (_chosen is null && input.LegalActions.All(a => a.Action != action)) return;
        Check(_chosen == action, $"Clicked for {action}, but the game chose {_chosen?.ToString() ?? "nothing"}.");
        if (_chosen is null) input.ClearSelection();

        Button CardButton(string field) => Field<Button>(hud.Card, field);
    }

    private static string TypeOf(MatchScreen match, PawnRef pawn) => match.Stage.Piece(pawn).Type.ToString();

    private void Listen(IClientEventBus events)
    {
        events.Subscribe<ConnectionStateChanged>(e =>
        {
            Log($"connection {e.State}");
            if (e.State == ConnectionState.Reconnecting && _match is not null) ShotLater("offline", 0.5);
        });
        events.Subscribe<SearchFailed>(e => Log($"search failed {e}"));
        events.Subscribe<MatchReady>(_ => Log("match ready"));
        events.Subscribe<MatchSnapshot>(e =>
        {
            _turn = e.View.TurnNumber;
            Log($"snapshot turn {_turn}, viewer {e.View.ViewerSeat}, seats {string.Join(" ", e.Seats)}");
        });
        events.Subscribe<InactivityWarning>(e => Log($"warning {e.TimeLeftMs} ms"));
        events.Subscribe<SeatControlChanged>(e =>
        {
            Log($"seat {e.Seat} is played by {e.Controller}");
            ShotLater($"control-{e.Controller}", 1);
        });
        events.Subscribe<MatchEnded>(e => Log($"match ended, places {string.Join(" ", e.Places)}, {e.Reason}"));
        events.Subscribe<MatchUpdate>(e =>
        {
            _turn = e.View.TurnNumber;
            foreach (var gameEvent in e.Events.Where(g => g is not (EffectTicked or TurnStarted or TurnEnded))) Log($"turn {_turn} {gameEvent}");
        });
    }

    private void OnEffect(Node node)
    {
        if (node is AudioStreamPlayer sound) Count(_sounds, sound.Stream.ResourcePath);
        else
        {
            var name = Count(_effects, node.SceneFilePath);
            ShotLater($"effect-{name}", 0.35);
        }

        static string Count(Dictionary<string, int> counts, string path)
        {
            var name = path == "" ? "MISSING" : path.GetFile().GetBaseName();
            counts[name] = counts.GetValueOrDefault(name) + 1;
            return name;
        }
    }

    private Task ClickAsync(Control control) => ClickAsync(control.GetGlobalRect().GetCenter());

    /// <summary>Goes through the viewport, so a panel that covers the target takes the click, as for a finger.</summary>
    private async Task ClickAsync(Vector2 position)
    {
        foreach (var pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                ButtonMask = pressed ? MouseButtonMask.Left : 0,
                Pressed = pressed,
                Position = position,
                GlobalPosition = position,
            }, inLocalCoords: true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async void ShotLater(string name, double seconds)
    {
        await Seconds(seconds);
        await ShotAsync(name);
    }

    /// <summary>Saves each picture once.</summary>
    private async Task ShotAsync(string name)
    {
        if (CommandLine.Value("shots") is not { } folder || !_shotNames.Add(name)) return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        DirAccess.MakeDirRecursiveAbsolute(folder);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
    }

    private async Task Seconds(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private T? Shown<T>(string name) where T : Control =>
        _main.FindChildren(name, owned: false).OfType<T>().FirstOrDefault(c => c.IsVisibleInTree());

    private static T? Find<T>(Node root) where T : Node =>
        root as T ?? root.GetChildren().Select(Find<T>).FirstOrDefault(n => n is not null);

    /// <summary>The modules keep these private, and only for this player they should not become public.</summary>
    private static T Field<T>(object owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

    private LegalAction Random(IReadOnlyList<LegalAction> actions) => actions[_random.RandiRange(0, actions.Count - 1)];

    private void Check(bool condition, string problem)
    {
        if (!condition) Problem(problem);
    }

    private void Problem(string text)
    {
        _problems++;
        Log($"PROBLEM {text}");
    }

    private static void Log(string text) =>
        GD.Print($"{DateTime.Now:HH:mm:ss.f} [{CommandLine.Value("label") ?? "player"}] {text}");
}
