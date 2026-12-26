using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.MatchView;
using Runepawn.Client.MatchView.Hud;
using Runepawn.Client.Ui;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.MatchView.Stage;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>The whole screen with real nodes and models, fed with recorded messages instead of a server.</summary>
internal sealed partial class MatchScreenTests : EngineTestCase, IScreenNavigator
{
    private readonly ClientEventBus _events = new(e => throw new InvalidOperationException("A handler failed.", e));
    private readonly FakeMatchServer _server = new();
    private readonly FakeSettings _settings = new();
    private MatchScreen _screen = null!;
    private Vector2I _scaleSize;
    private Window.ContentScaleAspectEnum _scaleAspect;

    public ScreenId Current { get; private set; } = ScreenId.Match;
    public void Show(ScreenId screen) => Current = screen;
    public void MountTab(ScreenId screen, string containerNodePath) => throw new NotSupportedException();

    [EngineTest]
    public async Task Recorded_match_ends_with_the_board_as_the_server_says()
    {
        foreach (var (seat, players) in new[] { (0, 2), (1, 2), (1, 3), (1, 4) })
        {
            var messages = await OpenAsync(seat, 0, players);
            foreach (var message in messages.Skip(1))
            {
                _events.Publish(message);
                for (var i = 0; i < 40; i++) _screen.Timeline.Advance(100);
                if (message is not MatchUpdate update) continue;

                foreach (var pawn in update.View.Seats.SelectMany(s => s.Pawns))
                {
                    var piece = _screen.Stage.Piece(pawn.Pawn);
                    Equal(pawn.Location, piece.Location);
                    Check(Mathf.IsEqualApprox(piece.Scale.X, BoardLayout.PawnScale(pawn.Location)), $"{pawn.Pawn} has size {piece.Scale.X}.");
                }
                if (update.View.Roll is { } roll) Equal(roll, update.View.ActiveSeat == seat ? _screen.Hud.Slot.Die.Face : _screen.Stage.DiceValue);
            }

            var winner = ((MatchEnded)messages[^1]).WinnerSeat;
            Check(_screen.Hud.Result.Visible, "The result must be visible.");
            Equal(winner == seat, _screen.Hud.Result.IsWon);
            await CloseAsync();
        }
    }

    [EngineTest]
    public async Task Things_on_the_board_show_the_colour_of_their_owner()
    {
        await OpenAsync(1, m => m.View.Traps.Count == 0);
        foreach (var kind in Enum.GetValues<BoardObjectKind>())
        {
            // Seat 1 is watching, so seat 0 is the enemy.
            _screen.Stage.PutObject(kind, 3, 0);
            Equal(Palette.Player(false), OwnerColor(kind));
            _screen.Stage.PutObject(kind, 3, 1);
            await NextFrameAsync();
            Equal(Palette.Player(true), OwnerColor(kind));
        }

        Color OwnerColor(BoardObjectKind kind)
        {
            var shape = _screen.Stage.FindChildren(kind.ToString(), nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>().Last();
            return Enumerable.Range(0, shape.Mesh.GetSurfaceCount()).Select(shape.GetActiveMaterial)
                .OfType<BaseMaterial3D>().First(m => m.ResourceName == ModelNames.PlayerColorMaterial).AlbedoColor;
        }
    }

    [EngineTest]
    public async Task Effects_of_a_pawn_are_stacked_above_it_with_the_shortest_at_the_bottom()
    {
        await OpenAsync(0, 0);
        var counter = new EffectCounter();
        AddChild(counter);

        counter.Show([Effect(StatusEffects.Poison, 3)]);
        Equal((StatusEffects.Poison, "3"), counter.Shown.Single());
        var single = counter.RowHeight;
        counter.Show([Effect(StatusEffects.Poison, 3), Effect(StatusEffects.Shield, 1), Effect(new("future"), 2), Effect(StatusEffects.Stunned, 4), Effect(StatusEffects.Bleeding, 5)]);
        Check(counter.Shown.SequenceEqual([(StatusEffects.Shield, "1"), (new("future"), "2"), (StatusEffects.Poison, "3"), (StatusEffects.Stunned, "4"), (StatusEffects.Bleeding, "5")]), "The effects that end first come first.");
        Equal(5, counter.GetChildren().OfType<Sprite3D>().Count());
        Check(counter.RowHeight < single, "More rows must be smaller.");
        counter.Show([Effect(StatusEffects.ExtraRoll, null), Effect(StatusEffects.Poison, 6)]);
        Check(counter.Shown.SequenceEqual([(StatusEffects.ExtraRoll, EffectCounter.EndlessSign), (StatusEffects.Poison, "6")]), "An effect without an end is at the bottom.");
        Check(ThemeDB.GetProjectTheme().DefaultFont.HasChar(EffectCounter.EndlessSign[0]), "The font of the game needs the sign of an effect without an end.");
        Check(counter.Width < 1.2f, $"The counter is {counter.Width} wide and covers the next pawn.");

        var many = Enumerable.Range(1, EffectCounter.MaxShown).Select(i => Effect(new($"future{i}"), i + 1)).ToList();
        counter.Show(many);
        Check(counter.Width < 1.45f, $"The counter is {counter.Width} wide and covers the next pawns.");
        many.Add(Effect(StatusEffects.Shield, 1));
        counter.Show(many);
        Equal(EffectCounter.MaxShown, counter.Shown.Count);
        Check(counter.Shown.All(row => row.Effect != StatusEffects.Shield), "An effect without a place must wait.");
        many.RemoveAll(effect => effect.Id.Value == "future5");
        counter.Show(many);
        Equal(StatusEffects.Shield, counter.Shown[0].Effect);
        counter.Show(many, stacks: 2);
        Equal(EffectCounter.MaxShown, counter.GetChildren().OfType<Sprite3D>().Count());
        counter.Show([], stacks: 2);
        Equal("2", counter.GetChildren().OfType<Label3D>().Single().Text);
        counter.Show([], stacks: 2, maxStacks: 3);
        Check(counter.GetChildren().OfType<Label3D>().Select(label => label.Text).Order().SequenceEqual(new[] { "2", "/3" }.Order()), "The number of stacks needs its limit.");
        counter.Show([Effect(StatusEffects.Poison, 4), Effect(StatusEffects.Shield, 1)], stacks: 2, maxStacks: 3);
        var middles = counter.GetChildren().OfType<Label3D>().Where(label => label.Text != "/3").Select(label => label.Offset.X * label.PixelSize).ToList();
        Check(middles.Count == 3 && middles.Max() - middles.Min() < 0.001f, $"The numbers must be below each other: {string.Join(", ", middles)}.");
        counter.Show([Effect(StatusEffects.Speed, 1) with { Power = 3 }]);
        Check(counter.GetChildren().OfType<Label3D>().Select(label => label.Text).Order().SequenceEqual(new[] { "1", "x3" }.Order()), "A stronger effect needs its power.");
        counter.Show([]);
        Check(!counter.Visible, "Without effects there is nothing to show.");
        counter.QueueFree();

        static StatusEffect Effect(StatusEffectId id, int? turns) => new(id, turns, new PawnRef(0, 0));
    }

    [EngineTest]
    public async Task Nothing_is_counted_above_a_pawn_in_home()
    {
        await OpenAsync(0, 0);
        var pawn = new PawnPiece(new PawnRef(0, 0), PawnTypes.Phoenix, Colors.Blue) { MaxStacks = 3 };
        AddChild(pawn);
        var counter = pawn.GetChildren().OfType<EffectCounter>().Single();
        pawn.Location = new PawnLocation(PawnZone.Track, 3);
        pawn.SetStacks(1);
        Check(counter.Visible, "A pawn on the board shows its stacks.");
        pawn.Location = new PawnLocation(PawnZone.Home, 0);
        Check(!counter.Visible, "A pawn that enters home hides its stacks.");
        pawn.SetStacks(2);
        Check(!counter.Visible, "A pawn in home shows nothing.");
        pawn.QueueFree();
    }

    [EngineTest]
    public async Task Rounds_are_counted_and_the_last_one_is_announced_once()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);
        var hud = _screen.Hud;
        hud.ShowState(update.View with { Round = 30, LastRound = 60 }, [], 0);
        Equal("Round 30", hud.Round.Text);

        Check(!hud.ShowRound(31), "Round 31 brings nothing new.");

        hud.ShowState(update.View with { Round = 59, LastRound = 60 }, [], 0);
        Equal("Round 59/60", hud.Round.Text);
        Check(hud.ShowRound(60), "The last round must be announced.");
        Equal("Last round!", hud.Messages.Shown?.Title);
        Equal("Last round", hud.Round.Text);

        Check(!hud.ShowRound(60), "The last round is announced once.");
        await WaitAsync(MatchTuning.AnnouncementSeconds + 0.5);
        Check(hud.Messages.Shown is null && hud.Round.Modulate.A == 0 && hud.Messages.Modulate.A == 0, "The round must disappear with the message.");
        hud.Announce("matchview.event.home");
        await WaitAsync(0.5);
        Check(hud.Round.Modulate.A == 1 && hud.Messages.Modulate.A == 1, "The round must appear with the message.");
        Check(hud.Round.GetGlobalRect().Position.Y >= hud.Opponents.GetGlobalRect().End.Y, "The counter covers the opponents.");
        hud.ShowResult([0, 1], MatchEndReason.RoundLimit);
        Equal("No rounds left. You did best", hud.Result.Text);

        async Task WaitAsync(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    [EngineTest]
    public async Task Board_is_covered_until_the_match_is_loaded()
    {
        var intro = () => _screen.Hud.GetChildren().OfType<IntroOverlay>().Single();
        var snapshot = (MatchSnapshot)RecordedMatch.Load(ProjectSettings.GlobalizePath("res://Tests/MatchView"), 0)[0];
        _server.Active = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(snapshot.Match));
        AddScreen();
        Check(intro().Visible, "The board must be covered from the first frame.");
        await NextFrameAsync();
        await NextFrameAsync();
        Check(intro().Visible && intro().GetGlobalRect().Encloses(_screen.Hud.OpenMenu.GetGlobalRect()), "The menu button must be covered too.");

        _events.Publish(snapshot);
        await NextFrameAsync();
        Check(intro() is { Visible: true, IsPlaying: true }, "The players of a new match come on the same cover.");
        await CloseAsync();

        // Back in a match that has already begun.
        await OpenAsync(0, m => m.Prompt is not null);
        Check(!intro().Visible, "The board of a running match must be uncovered.");
    }

    [EngineTest]
    public async Task Every_player_has_a_side_of_the_board_in_their_colour()
    {
        foreach (var players in new[] { 2, 3, 4 })
        {
            await OpenAsync(1, 0, players);
            var layout = new BoardLayout(1, players);
            var sides = _screen.Stage.GetChildren().OfType<Node3D>()
                .Where(node => node.SceneFilePath.StartsWith(AssetFolders.Models + ModelNames.Side(""))).ToList();
            Equal(Board.MaxPlayers, sides.Count);

            string[] inTurnOrder = ["blue", "red", "green", "yellow"];
            for (var seat = 0; seat < players; seat++)
            {
                // The viewer has seat 1.
                var name = ModelNames.Side(inTurnOrder[(seat - 1 + players) % players]);
                var side = sides.Single(node => node.SceneFilePath.GetFile().GetBaseName() == name);
                var middle = (Node3D)side.FindChild("SignBase", owned: false);
                var pawn = layout.Position(new PawnRef(seat, 0), new PawnLocation(PawnZone.StartBase, 0));
                Check(middle.GlobalPosition.DistanceTo(pawn) < 2, $"{name} is not where seat {seat} of {players} sits.");
            }
            Equal(Board.MaxPlayers - players, sides.Count(node => node.SceneFilePath.GetFile().GetBaseName() == ModelNames.Side(ModelNames.Grove)));
            await CloseAsync();
        }
    }

    [EngineTest]
    public async Task Every_opponent_has_a_tile_in_turn_order()
    {
        foreach (var players in new[] { 3, 4 })
        {
            await OpenAsync(1, 0, players);
            var hud = _screen.Hud;

            var tiles = Enumerable.Range(1, players - 1).Select(turns => hud.Opponents.Panels[(1 + turns) % players]).ToList();
            Check(tiles.Zip(tiles.Skip(1)).All(pair => pair.First.GetGlobalRect().End.X < pair.Second.GetGlobalRect().Position.X), "The tiles must stand in turn order.");
            hud.ShowActiveSeat(0);
            Equal(1, tiles.Count(tile => tile.IsActive));
            Check(hud.Opponents.Panels[0].IsActive, "The tile of the active player must light up.");
            hud.ShowActiveSeat(1);
            Check(!tiles.Any(tile => tile.IsActive), "It is the viewer's turn.");
            await CloseAsync();
        }
    }

    [EngineTest]
    public async Task Menu_stands_next_to_the_opponents_when_there_is_room()
    {
        foreach (var players in new[] { 2, 3, 4 })
        {
            await OpenAsync(1, 0, players);
            await NextFrameAsync();
            var hud = _screen.Hud;
            var (row, menu) = (hud.Opponents.GetGlobalRect(), hud.OpenMenu.GetGlobalRect());

            Equal(players < 4, row.Encloses(menu));
            Check(hud.Opponents.Panels.Values.All(tile => row.Encloses(tile.GetGlobalRect()) && !tile.GetGlobalRect().Intersects(menu)), "The menu button covers an opponent.");
            Equal(row.Position.X, hud.Opponents.Panels.Values.Min(tile => tile.GetGlobalRect().Position.X));

            var (messages, round) = (hud.Messages.GetGlobalRect(), hud.Round.GetGlobalRect());
            Check(Mathf.Abs(round.GetCenter().Y - messages.Position.Y - MessageBar.LineHeight / 2f) < 1, $"The round must be written into the upper line of the messages: {round}, {messages}.");
            if (players == 4) Check(Mathf.Abs(menu.GetCenter().Y - messages.GetCenter().Y) < 1, "The menu must stand in the middle of the messages.");
            await CloseAsync();
        }
    }

    [EngineTest]
    public async Task Banner_shows_the_time_the_effects_or_the_pawns_and_opens_the_list()
    {
        await OpenAsync(1, 0, players: 4);
        var hud = _screen.Hud;
        var banner = hud.Opponents.Panels[0];

        hud.ShowActiveSeat(1);
        banner.ShowEffects([]);
        Equal(BannerState.Homes, banner.State);
        Check(!banner.GetNode<Button>("Effects").IsVisibleInTree(), "There is no list to open.");

        banner.ShowEffects([new(StatusEffects.Speed, 2), new(StatusEffects.Shield, null, PawnTypes.Wizard), new(StatusEffects.Renewal), new(StatusEffects.Poison, 3)]);
        Equal(BannerState.Effects, banner.State);
        await NextFrameAsync();
        var icons = banner.FindChildren("*", "", owned: false).OfType<EffectIcon>().ToList();
        Check(icons.Count > 0 && icons.All(icon => banner.GetGlobalRect().Encloses(icon.GetGlobalRect())), "The effects do not fit on the banner.");

        banner.GetNode<Button>("Effects").EmitSignal(BaseButton.SignalName.Pressed);
        Check(hud.Effects.Visible && !hud.Cards.Visible, "The list must take the place of the cards.");
        banner.GetNode<Button>("Effects").EmitSignal(BaseButton.SignalName.Pressed);
        Check(!hud.Effects.Visible && hud.Cards.Visible, "The cards must be back.");

        hud.ShowActiveSeat(0);
        Equal(BannerState.Time, banner.State);
        Equal(BannerState.Homes, hud.Own!.State);
    }

    [EngineTest]
    public async Task Effects_of_the_viewer_stand_next_to_the_name_all_the_time()
    {
        await OpenAsync(1, 0, players: 4);
        var own = _screen.Hud.Own!;
        List<EffectIcon> Icons() => [.. own.FindChildren("*", "", owned: false).OfType<EffectIcon>().Where(icon => icon.IsVisibleInTree())];

        own.ShowEffects([]);
        Equal(0, Icons().Count);

        own.ShowEffects([new(StatusEffects.Speed, 2), new(StatusEffects.Shield), new(StatusEffects.Poison, 3, PawnTypes.Trapper), new(StatusEffects.Renewal), new(StatusEffects.Speed), new(StatusEffects.Shield)]);
        foreach (var isActive in new[] { true, false })
        {
            own.SetActive(isActive);
            own.ShowBot(isActive);
            await NextFrameAsync();
            Equal(isActive ? BannerState.Time : BannerState.Homes, own.State);
            var name = own.FindChildren("*", nameof(Label), owned: false).Cast<Label>().First(label => label.Text == (isActive ? "Bot" : own.Player.Name)).GetGlobalRect();
            Check(Icons().Count > 0 && Icons().All(icon => own.GetGlobalRect().Encloses(icon.GetGlobalRect()) && !name.Intersects(icon.GetGlobalRect())), "The effects do not fit next to the name.");
        }
    }

    [EngineTest]
    public async Task Die_rolls_inside_the_base_without_touching_the_pawns()
    {
        await OpenAsync(1, 0, players: 4);
        var layout = new BoardLayout(1, 4);

        foreach (var pawn in Enumerable.Range(0, 4).SelectMany(s => Enumerable.Range(0, Board.PawnsPerPlayer).Select(i => new PawnRef(s, i))))
        {
            var distance = _screen.Stage.Piece(pawn).Position.DistanceTo(layout.DiceTray(pawn.Seat));
            Check(distance is > 1.1f and < 1.2f, $"{pawn} stands {distance} from the die.");
        }
    }

    [EngineTest]
    public async Task Roll_button_sends_the_roll()
    {
        await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is RollDice));

        Check(_screen.Hud.Slot.Roll.IsVisibleInTree(), "The die must wait for a touch.");
        _screen.Hud.Slot.Roll.EmitSignal(BaseButton.SignalName.Pressed);

        Equal(new RollDice(), _server.Submitted.Single().Action);
        Check(!_screen.Hud.Slot.Roll.IsVisibleInTree(), "Only one action may be sent for one decision.");
    }

    [EngineTest]
    public async Task Buttons_added_later_make_the_press_sound()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var sound = _screen.Hud.GetChildren().OfType<ButtonSound>().Single();
        Check(!sound.Playing, "Nothing was pressed yet.");

        // The pawn buttons exist only after the first snapshot.
        _screen.Hud.Cards.FindChildren("*", nameof(Button), owned: false)[0].EmitSignal(BaseButton.SignalName.Pressed);

        Check(sound.Playing, "The press must be heard.");
    }

    [EngineTest]
    public async Task Error_of_an_action_is_shown_as_text()
    {
        _server.SubmitResult = () => Task.FromResult(Result.Fail(ErrorCode.NoConnection));
        await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is RollDice));

        _screen.Hud.Slot.Roll.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrameAsync();

        var text = _screen.Hud.Messages.Shown?.Title ?? "";
        Check(text != "" && !text.StartsWith("error."), $"The player sees '{text}'.");
    }

    [EngineTest]
    public async Task Card_of_a_pawn_moves_it()
    {
        var update = await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is MovePawn));
        var move = (MovePawn)update.Prompt!.LegalActions.First(a => a.Action is MovePawn).Action;
        Check(_screen.Hud.Slot is { Roll.Visible: false, Die.Visible: true } && _screen.Hud.Slot.Die.Value == update.View.Roll, "The die must lie with its value until the move.");

        _screen.Hud.Cards.Of(move.Pawn).EmitSignal(BaseButton.SignalName.Pressed);

        Equal(move, _server.Submitted.Single().Action);
    }

    /// <summary>The whole board is visible, so a pawn outside the free area means that touches look in the wrong place.</summary>
    [EngineTest]
    public async Task Touches_find_every_pawn_inside_the_visible_board()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);
        var (top, bottom) = _screen.Hud.FreeArea;
        var board = new Rect2(0, top, _screen.GetViewportRect().Size.X, bottom - top);

        foreach (var pawn in update.View.Seats.SelectMany(s => s.Pawns).Select(p => p.Pawn))
        {
            var point = _screen.Stage.ScreenPosition(pawn);
            Check(board.HasPoint(point), $"{pawn} is touched at {point}, outside {board}.");
        }
    }

    [EngineTest]
    public async Task Two_fingers_enlarge_the_board_and_a_button_shows_all_of_it()
    {
        var update = await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is MovePawn));
        var move = (MovePawn)update.Prompt!.LegalActions.First(a => a.Action is MovePawn).Action;
        var before = _screen.Stage.ScreenPosition(move.Pawn);
        var (top, bottom) = _screen.Hud.FreeArea;
        var middle = new Vector2(_screen.GetViewportRect().Size.X / 2, (top + bottom) / 2);

        Finger(0, middle + Vector2.Left * 100, true);
        Finger(1, middle + Vector2.Right * 100, true);
        _screen._GuiInput(new InputEventScreenDrag { Index = 1, Position = middle + Vector2.Right * 300 });
        Finger(1, default, false);
        Finger(0, default, false);

        Check(_screen.Zoom.Scale > 1.9f && _screen.Hud.WholeBoard.Visible, "The board must be larger.");
        var expected = before * _screen.Zoom.Scale + _screen.Zoom.Offset;
        Check(_screen.Stage.ScreenPosition(move.Pawn).DistanceTo(expected) < 2, $"The pawn is at {_screen.Stage.ScreenPosition(move.Pawn)}, not {expected}.");
        Equal(0, _server.Submitted.Count);

        _screen.Hud.WholeBoard.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_screen.Stage.ScreenPosition(move.Pawn).DistanceTo(before) < 2 && !_screen.Hud.WholeBoard.Visible, "The whole board must be back.");

        void Finger(int index, Vector2 position, bool pressed) =>
            _screen._GuiInput(new InputEventScreenTouch { Index = index, Position = position, Pressed = pressed });
    }

    [EngineTest]
    public async Task One_finger_moves_the_board_up_and_a_button_brings_it_back()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var pawn = new PawnRef(0, 0);
        var before = _screen.Stage.ScreenPosition(pawn);
        var middle = new Vector2(500, _screen.Hud.FreeArea.Top + 300);

        _screen._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = middle });
        _screen._GuiInput(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = middle + Vector2.Up * 400, Relative = Vector2.Up * 400 });
        _screen._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = middle + Vector2.Up * 400 });

        var expected = before + Vector2.Up * _screen.Hud.BoardLift;
        Check(_screen.Hud.BoardLift > 50 && _screen.Stage.ScreenPosition(pawn).DistanceTo(expected) < 2, $"The pawn is at {_screen.Stage.ScreenPosition(pawn)}, not {expected}.");
        Check(_screen.Hud.WholeBoard.Visible, "The way back must be shown.");
        Equal(0, _server.Submitted.Count);

        _screen.Hud.WholeBoard.EmitSignal(BaseButton.SignalName.Pressed);
        Check(_screen.Stage.ScreenPosition(pawn).DistanceTo(before) < 2 && !_screen.Hud.WholeBoard.Visible, "The board must be back.");
    }

    [EngineTest]
    public async Task Tapping_a_marked_pawn_moves_it()
    {
        var update = await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is MovePawn));
        var move = (MovePawn)update.Prompt!.LegalActions.First(a => a.Action is MovePawn).Action;

        _screen.TapBoard(_screen.Stage.ScreenPosition(move.Pawn));

        Equal(move, _server.Submitted.Single().Action);
    }

    [EngineTest]
    public async Task Ability_with_a_target_is_used_from_the_card()
    {
        var update = await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is UseAbility { Target: not null }));
        var use = (UseAbility)update.Prompt!.LegalActions.First(a => a.Action is UseAbility { Target: not null }).Action;
        Check(_screen.Hud.Cards.Of(use.Pawn).IsLit, "The ability button must light up.");

        _screen.TapBoard(_screen.Stage.ScreenPosition(use.Pawn));
        Check(_screen.Hud.Card is { Visible: true, CanUse: true }, "The card must offer the ability.");
        _screen.Hud.UseSelected();
        Equal(0, _server.Submitted.Count);
        _screen.TapBoard(_screen.Stage.ScreenPosition(use.Target!.Value));

        Equal(use, _server.Submitted.Single().Action);
    }

    [EngineTest]
    public async Task Inactivity_warning_shows_and_disappears()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);

        _events.Publish(new InactivityWarning(update.Match, 30_000));
        Check(_screen.Hud.IsWarningVisible, "No warning.");
        _events.Publish(new SeatControlChanged(update.Match, 0, SeatController.Bot));
        Check(!_screen.Hud.IsWarningVisible && _screen.Hud.Disconnected.IsOpen, "The player must see that they were disconnected.");
        _events.Publish(new SeatControlChanged(update.Match, 0, SeatController.Player));
        Check(!_screen.Hud.Disconnected.IsOpen, "The window must disappear.");
    }

    [EngineTest]
    public async Task Banner_and_window_count_down_the_time_to_return()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);
        var banner = _screen.Hud.Opponents.Panels[1];

        _events.Publish(new SeatControlChanged(update.Match, 1, SeatController.Bot, 120_000));
        await NextFrameAsync();
        await NextFrameAsync();
        Check(HasText(banner, "Bot 2:00") || HasText(banner, "Bot 1:59"), "The banner must show the time instead of the name.");
        _events.Publish(new SeatControlChanged(update.Match, 1, SeatController.Bot));
        await NextFrameAsync();
        await NextFrameAsync();
        Check(HasText(banner, "Bot"), "Nobody can return, so there is no time.");
        _events.Publish(new SeatControlChanged(update.Match, 1, SeatController.Player));
        await NextFrameAsync();
        Check(HasText(banner, banner.Player.Name), "The name must come back with the player.");

        _events.Publish(new SeatControlChanged(update.Match, 0, SeatController.Bot, 120_000));
        await NextFrameAsync();
        await NextFrameAsync();
        await NextFrameAsync();
        var texts = _screen.Hud.Disconnected.FindChildren("*", nameof(Label), owned: false).Cast<Label>().Select(label => label.Text).ToList();
        Check(texts.Any(text => text.Contains("2:00") || text.Contains("1:59")), $"The window must show the time that is left: {string.Join(" | ", texts)}");

        static bool HasText(Node node, string text) => node.FindChildren("*", nameof(Label), owned: false).Cast<Label>().Any(label => label.Text == text);
    }

    [EngineTest]
    public async Task Leaving_friends_has_no_penalty()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        MatchSeat[] seats = [.. Enumerable.Range(0, 2).Select(seat => new MatchSeat(seat, new PlayerSummary(PlayerId.New(), "Mira"), SeatController.Player))];
        foreach (var amongFriends in new[] { false, true })
        {
            _screen.Hud.ShowSeats(seats, 0, amongFriends);
            _screen.Hud.PressBack();
            _screen.Hud.Menu.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Single(b => b.Text == "matchview.menu.leave").EmitSignal(BaseButton.SignalName.Pressed);
            Equal(!amongFriends, _screen.Hud.Leave.FindChildren("*", nameof(Label), owned: false).Cast<Label>().Single(l => l.Text == "matchview.leave.penalty").Visible);
            _screen.Hud.Leave.Close();
        }
    }

    [EngineTest]
    public async Task Last_player_chooses_between_the_win_and_playing_on()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);
        var window = _screen.Hud.LastPlayer;
        _events.Publish(new SeatControlChanged(update.Match, 1, SeatController.Bot, 120_000));
        Check(!window.IsOpen, "The opponent may still return.");

        _events.Publish(new SeatControlChanged(update.Match, 1, SeatController.Bot));
        Check(window.IsOpen, "The player must be asked.");
        Press("PlayOn");
        Check(!window.IsOpen, "The match must be back.");
        Equal(0, _server.Leaves);

        // The menu brings the same choice back.
        _screen.Hud.PressBack();
        _screen.Hud.Menu.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Single(b => b.Text == "matchview.menu.leave").EmitSignal(BaseButton.SignalName.Pressed);
        Check(window.IsOpen && !_screen.Hud.Leave.IsOpen, "There is no penalty to warn about.");
        Press("Finish");
        Equal(1, _server.Leaves);
        _events.Publish(new MatchEnded(update.Match, [0, 1], MatchEndReason.PlayersLeft));
        for (var waited = 0; waited < 50 && !_screen.Hud.Result.Visible; waited++) await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
        Check(_screen.Hud.Result.Visible, "The win must be shown.");

        void Press(string name) => ((Button)window.FindChild(name, owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
    }

    [EngineTest]
    public async Task Short_break_shows_a_message_and_a_longer_one_the_window()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var (messages, window) = (_screen.Hud.Messages, _screen.Hud.Disconnected);

        _events.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
        Check(messages.Shown is { Tone: MessageTone.Problem } && !window.IsOpen, "A short break must not cover the board.");
        for (var waited = 0; waited < 50 && !window.IsOpen; waited++) await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
        Check(window.IsOpen, "A longer break must open the window.");
        await NextFrameAsync();
        Check(messages.Shown is null, "The window replaces the message.");
        Check(!((Button)window.FindChild("Return", owned: false)).IsVisibleInTree(), "There is nothing to press without a connection.");

        _events.Publish(new ConnectionStateChanged(ConnectionState.Connected));
        Check(messages.Shown is not { Tone: MessageTone.Problem } && !window.IsOpen, "Everything must disappear with the connection.");
    }

    [EngineTest]
    public async Task Touch_answers_the_warning_and_the_button_takes_the_match_back_from_the_bot()
    {
        var update = await OpenAsync(0, m => m.Prompt is not null);
        Touch();
        Equal(0, _server.Confirmations);

        _events.Publish(new InactivityWarning(update.Match, 30_000));
        Touch();
        Equal(1, _server.Confirmations);

        _events.Publish(new SeatControlChanged(update.Match, 0, SeatController.Bot));
        Touch();
        Equal(1, _server.Confirmations);
        ((Button)_screen.Hud.Disconnected.FindChild("Return", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        Equal(2, _server.Confirmations);

        void Touch()
        {
            foreach (var pressed in new[] { true, false })
                _screen.GetViewport().PushInput(new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left, Pressed = pressed, Position = new Vector2(5, 500), GlobalPosition = new Vector2(5, 500),
                }, inLocalCoords: true);
        }
    }

    /// <summary>A text that is too long pushes the right edge of the button, which then stands out of the middle.</summary>
    [EngineTest]
    public async Task Main_buttons_of_windows_are_as_wide_as_their_place_in_every_language()
    {
        var rows = new VBoxContainer();
        AddChild(rows);
        foreach (var (module, key) in new[]
        {
            ("MatchView", "matchview.away.return"), ("MatchView", "matchview.finished.watch"), ("MatchView", "matchview.leave.stay"),
            ("MatchView", "matchview.menu.back"), ("MatchView", "matchview.result.menu"), ("Menu", "menu.mode.choose"), ("ShopView", "shop.to_loadout"),
        })
            foreach (var locale in new[] { "pl", "en" })
            {
                var texts = Json.ParseString(FileAccess.GetFileAsString($"res://Modules/{module}/Translations/{locale}.json")).AsGodotDictionary<string, string>();
                var button = WindowButtons.AddMain(rows, "Main", texts[key], () => { });
                await NextFrameAsync();
                var place = button.GetParent<Control>().Size.X;
                Check(button.Size.X * button.Scale.X <= place + 1, $"{locale} {key}: {button.Size.X * button.Scale.X} in {place}.");
            }
        rows.Free();
    }

    [EngineTest]
    public async Task Panels_fit_on_the_screen()
    {
        await OpenAsync(0, m => m.Prompt is not null);

        var (top, bottom) = _screen.Hud.FreeArea;
        var height = _screen.GetViewportRect().Size.Y;
        Check(top is > 100 and < 520, $"The banners, the round and the messages end at {top}.");
        Check(bottom > height * 0.55f, $"The controls start at {bottom} of {height}.");
        foreach (var pawn in Enumerable.Range(0, 2).SelectMany(s => Enumerable.Range(0, Board.PawnsPerPlayer).Select(i => new PawnRef(s, i))))
            Check(_screen.Stage.ScreenPosition(pawn).Y > top && _screen.Stage.ScreenPosition(pawn).Y < bottom, $"A panel covers {pawn}.");
    }

    /// <summary>The areas that phones leave for a screen, from a short 16:9 one to an unfolded one.</summary>
    [EngineTest]
    public async Task Buttons_are_safe_and_large_on_every_phone()
    {
        const int cutout = 110, bar = 90, smallestButton = 144;
        await OpenAsync(0, m => m.Prompt is { } prompt && prompt.LegalActions.Any(a => a.Action is UseAbility));
        (_screen.OffsetTop, _screen.OffsetBottom) = (cutout, -bar);
        var hud = _screen.Hud;

        foreach (var size in new Vector2I[] { new(1080, 1720), new(1080, 1920), new(1080, 2340), new(1080, 2640), new(1720, 1920) })
        {
            GetWindow().ContentScaleSize = size + new Vector2I(0, cutout + bar);
            hud.ShowZoomed(true);
            hud.Choose(null);
            await NextFrameAsync();
            await NextFrameAsync();
            var board = hud.FreeArea;
            CheckButtons("turn");
            Check(board.Bottom - board.Top > 750, $"{size}: the board has only {board}.");
            // The far edge of the tiles, under messages that come back over a board that was moved up.
            var tiles = GetViewport().GetCamera3D().UnprojectPosition(new Vector3(0, 0, -5.5f)).Y - hud.BoardLift;
            var messages = hud.GetChildren().OfType<MessageBar>().Single().GetGlobalRect().End.Y;
            Check(tiles > messages, $"{size}: the messages end at {messages} and cover the tiles from {tiles}.");

            foreach (var pawn in Enumerable.Range(0, Board.PawnsPerPlayer).Select(slot => new PawnRef(0, slot)))
            {
                _screen.TapBoard(_screen.Stage.ScreenPosition(pawn));
                await NextFrameAsync();
                await NextFrameAsync();
                CheckButtons($"card of {pawn}");
                Equal(board, hud.FreeArea);
            }

            hud.ShowProblem(MatchProblem.LoadFailed, ErrorCode.Unknown);
            await NextFrameAsync();
            await NextFrameAsync();
            CheckButtons("message");
            Check(_screen.GetGlobalRect().Encloses(hud.Message.Frame.GetGlobalRect()), $"{size}: the message is at {hud.Message.Frame.GetGlobalRect()}.");
            hud.ShowProblem(null);

            foreach (var (window, open) in new (SheetWindow, Action)[] { (hud.Menu, hud.Menu.Open), (hud.Leave, () => hud.Leave.Open("Result", penalty: true)), (hud.Finished, () => hud.Finished.Open(2, 2)) })
            {
                open();
                await NextFrameAsync();
                await NextFrameAsync();
                CheckButtons(window.GetType().Name);
                Check(_screen.GetGlobalRect().Encloses(window.Frame.GetGlobalRect()), $"{size}: the window is at {window.Frame.GetGlobalRect()}.");
                window.Close();
            }

            hud.ShowResult([0, 1], MatchEndReason.AllPawnsHome);
            await NextFrameAsync();
            await NextFrameAsync();
            CheckButtons("result");
            Check(hud.Result.GetGlobalRect().Encloses(_screen.GetViewportRect()), $"{size}: the result does not cover the screen.");
            hud.Result.Visible = false;

            void CheckButtons(string state)
            {
                var safe = _screen.GetGlobalRect().Grow(0.5f);
                foreach (var button in hud.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Where(b => b.IsVisibleInTree()))
                {
                    var rect = button is TouchButton small ? small.GetGlobalTransform() * small.TouchArea : button.GetGlobalRect();
                    Check(safe.Encloses(rect) && rect.Size.X >= smallestButton && rect.Size.Y >= smallestButton,
                        $"{size}, {state}: the button '{button.Text}' is at {rect}, the safe area is {safe}.");
                }
            }
        }
    }

    [EngineTest]
    public async Task Player_leaves_through_the_menu_and_has_to_confirm()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var hud = _screen.Hud;

        hud.OpenMenu.EmitSignal(BaseButton.SignalName.Pressed);
        Check(hud.Menu.IsOpen, "The menu must open.");
        var sliders = hud.Menu.FindChildren("*", nameof(HSlider), owned: false).Cast<HSlider>().ToList();
        Check(Mathf.IsEqualApprox((float)sliders[0].Value, 0.6f), "The slider must show the volume.");
        sliders[0].Value = 0.25;
        Equal(new ClientSettings(0.25f, 0.8f, Language.English), _settings.Current);
        Press(hud.Menu, "matchview.menu.leave");
        Check(hud.Leave.IsOpen && !hud.Menu.IsOpen, "The player must be asked first.");
        Press(hud.Leave, "matchview.leave.stay");
        Equal(0, _server.Leaves);
        Check(!hud.Leave.IsOpen, "The match must be back.");

        hud.OpenMenu.EmitSignal(BaseButton.SignalName.Pressed);
        Press(hud.Menu, "matchview.menu.leave");
        Press(hud.Leave, "matchview.leave.confirm");
        Equal(1, _server.Leaves);
        Equal(ScreenId.Home, Current);

        static void Press(Node window, string text) =>
            window.FindChildren("*", nameof(Button), owned: false).Cast<Button>().Single(b => b.Text == text).EmitSignal(BaseButton.SignalName.Pressed);
    }

    [EngineTest]
    public async Task Back_button_opens_and_closes_the_menu()
    {
        await OpenAsync(0, m => m.Prompt is not null);

        Check(_screen.HandleBackButton() && _screen.Hud.Menu.IsOpen, "The menu must open.");
        Check(_screen.HandleBackButton() && !_screen.Hud.Menu.IsOpen, "The menu must close.");
        Equal(0, _server.Leaves);
    }

    [EngineTest]
    public async Task Four_players_get_places_and_may_leave_early()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var hud = _screen.Hud;

        FourPlayers.Show(hud, viewer: 1, finished: [2, 1]);
        Check(hud.Finished.IsOpen, "The player has a place, so the choice must be there.");
        _screen.HandleBackButton();
        Check(hud.Finished.IsOpen && !hud.Finished.GetNode<Control>("Close").Visible, "The player has to choose.");
        ((Button)hud.Finished.FindChild("Watch", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        FourPlayers.Show(hud, viewer: 1, finished: [2, 1]);
        Check(!hud.Finished.IsOpen, "The question must not come back.");

        foreach (var (places, title) in new[]
                 {
                     (new[] { 1, 0, 2, 3 }, "matchview.result.won"), ([0, 1, 2, 3], "matchview.place.2"),
                     ([0, 2, 1, 3], "matchview.place.3"), ([0, 2, 3, 1], "matchview.result.lost"),
                 })
        {
            hud.ShowResult(places, MatchEndReason.AllPawnsHome);
            await NextFrameAsync();
            Check(hud.Result.Visible && hud.Result.TitleKey == title, $"Expected {title}, got {hud.Result.TitleKey}.");
            Equal(4, hud.Result.FindChildren("*", nameof(Control), owned: false).OfType<ResultRow>().Count());
        }
    }

    /// <summary>Seat 3 left, so it is last, and the match ended before the viewer brought all pawns home.</summary>
    [EngineTest]
    public async Task Place_before_a_player_who_left_does_not_say_that_all_pawns_are_home()
    {
        await OpenAsync(0, m => m.Prompt is not null);
        var hud = _screen.Hud;

        FourPlayers.Show(hud, viewer: 1, finished: [0, 2]);
        hud.ShowResult([0, 2, 1, 3], MatchEndReason.AllPawnsHome);
        Equal("matchview.place.3", hud.Result.TitleKey);
        Equal("Bartek wins this match", hud.Result.Text);

        FourPlayers.Show(hud, viewer: 1, finished: [0, 1]);
        hud.ShowResult([0, 1, 2, 3], MatchEndReason.AllPawnsHome);
        Equal("All your pawns are home", hud.Result.Text);
    }

    [EngineTest]
    public async Task End_is_shown_on_the_board_before_the_result()
    {
        foreach (var (seat, caption, skip) in new[] { (1, "matchview.ending.won", "touch"), (1, "matchview.ending.won", "back"), (0, "", null) })
        {
            var messages = await OpenAsync(seat, m => m.Prompt is null && m.View.Phase == TurnPhase.Finished);
            var hud = _screen.Hud;
            _events.Publish(new MatchEnded(messages.Match, [1, 0], MatchEndReason.AllPawnsHome));
            await NextFrameAsync();
            Check(hud.Ending.Visible && !hud.Result.Visible, "The board must be seen first.");
            Equal(caption, hud.Ending.Caption);

            if (skip == "touch") hud.Ending._GuiInput(new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left });
            if (skip == "back") Check(_screen.HandleBackButton(), "The back button must be used.");
            for (var i = 0; skip is null && i < 20; i++) _screen.Timeline.Advance(0.1f);
            for (var i = 0; i < 5 && !hud.Result.Visible; i++) await NextFrameAsync();
            Check(hud.Result.Visible, "The result must follow.");
            Check(!hud.Menu.IsOpen, "The menu has no use any more.");
            await CloseAsync();
        }
    }

    [EngineTest]
    public async Task Things_on_the_board_grow_and_shrink()
    {
        await OpenAsync(1, m => m.View.Traps.Count == 0);
        var stage = _screen.Stage;
        stage.PutObject(BoardObjectKind.Trap, 3, 0);
        var trap = stage.FindChildren(nameof(BoardObjectKind.Trap), nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>().Last();
        Check(Size() < 0.5f, "It starts small.");
        _screen.Timeline.Advance(1);
        Check(Mathf.IsEqualApprox(Size(), 1, 0.01f), "It ends at its full size.");
        stage.RemoveObject(3);
        _screen.Timeline.Advance(0.15f);
        Check(Size() < 1, "It gets smaller.");
        _screen.Timeline.Advance(1);
        await NextFrameAsync();
        Check(!IsInstanceValid(trap), "Nothing may be left.");

        float Size() => trap.GlobalBasis.X.Length();
    }

    [EngineTest]
    public async Task Without_a_match_the_menu_opens()
    {
        _server.Active = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(null));
        AddScreen();
        await NextFrameAsync();

        Equal(ScreenId.Home, Current);
    }

    private async Task<IReadOnlyList<ServerMessage>> OpenAsync(int seat, int at, int players = 2)
    {
        var messages = RecordedMatch.Load(ProjectSettings.GlobalizePath("res://Tests/MatchView"), seat, players);
        var snapshot = (MatchSnapshot)messages[0];
        if (messages[at] is MatchUpdate update)
            snapshot = snapshot with
            {
                View = update.View,
                Prompt = update.Prompt,
                LastEventNumber = update.FirstEventNumber + update.Events.Count - 1,
            };
        _server.Active = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(snapshot.Match));
        _server.OnJoin = () => _events.Publish(snapshot);
        AddScreen();
        await NextFrameAsync();
        for (var i = 0; i < 40; i++) _screen.Timeline.Advance(100);
        return messages;
    }

    /// <summary>Opens the match right after the first message that fits.</summary>
    private async Task<MatchUpdate> OpenAsync(int seat, Func<MatchUpdate, bool> when)
    {
        var messages = RecordedMatch.Load(ProjectSettings.GlobalizePath("res://Tests/MatchView"), seat);
        var at = messages.ToList().FindIndex(m => m is MatchUpdate update && when(update));
        await OpenAsync(seat, at);
        return (MatchUpdate)messages[at];
    }

    private void AddScreen()
    {
        // The window of a headless run is a square, which hides mistakes in the shape of the picture.
        (_scaleSize, _scaleAspect) = (GetWindow().ContentScaleSize, GetWindow().ContentScaleAspect);
        (GetWindow().ContentScaleSize, GetWindow().ContentScaleAspect) = (new Vector2I(1080, 2400), Window.ContentScaleAspectEnum.Ignore);

        var localizer = new Localizer();
        localizer.Load(["res://App/Translations", "res://Ui/Translations", "res://Modules/MatchView/Translations"]);
        _screen = GD.Load<PackedScene>("res://Modules/MatchView/MatchScreen.tscn").Instantiate<MatchScreen>();
        _screen.Initialize(new ServiceCollection()
            .AddSingleton<IClientEventBus>(_events)
            .AddSingleton<IScreenNavigator>(this)
            .AddSingleton<ILocalizer>(localizer)
            .AddSingleton<IMatchClient>(_server)
            .AddSingleton<ILoadoutClient>(_server)
            .AddSingleton<ISettingsStore>(_settings)
            .BuildServiceProvider());
        AddChild(_screen);
    }

    private async Task CloseAsync()
    {
        (GetWindow().ContentScaleSize, GetWindow().ContentScaleAspect) = (_scaleSize, _scaleAspect);
        _screen.QueueFree();
        await NextFrameAsync();
    }
}
