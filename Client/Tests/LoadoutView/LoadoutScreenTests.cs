using Godot;
using Runepawn.Client.LoadoutView;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.LoadoutView;

internal sealed partial class LoadoutScreenTests : EngineTestCase
{
    private readonly FakeLoadoutClient _client = new();
    private readonly FakeEconomyClient _economy = new();
    private readonly FakeNavigator _navigator = new(ScreenId.Loadout);
    private LoadoutScreen _screen = null!;

    [EngineTest]
    public async Task Shows_the_loadout_and_the_collection()
    {
        await OpenAsync();

        Equal(4, Places.Count);
        Equal(6, Cards("%PawnGrid").Count);
        Check(!_screen.GetNode<Control>("%Commanders").Visible, "There is no choice with one commander.");
        Check(HasText(Places[0], "pawn.wolf.name"), "The first slot must hold the Wolf.");
    }

    [EngineTest]
    public async Task Every_card_has_a_picture()
    {
        await OpenAsync();

        foreach (var card in Cards("%PawnGrid"))
            Check(card.FindChildren("*", "TextureRect", owned: false).Cast<TextureRect>().All(picture => picture.Texture is not null), "A model is missing.");
    }

    [EngineTest]
    public async Task Filter_leaves_one_ability_type()
    {
        await OpenAsync();

        Press(_screen.GetNode("%Filters").GetChild<Button>(1));
        Equal(2, Cards("%PawnGrid").Count);

        Press(_screen.GetNode("%Filters").GetChild<Button>(3));
        Equal(0, Cards("%PawnGrid").Count);
        Check(_screen.GetNode<Control>("%NoPawns").Visible, "An empty list is explained.");
    }

    [EngineTest]
    public async Task Set_filter_shows_the_set_with_its_progress()
    {
        FakeServices.AddMorePawns(_client);
        FakeServices.AddSets(_client);
        _client.OwnedPawns.Remove(PawnTypes.Berserker);
        await OpenAsync();
        Equal(6, SetFilters.Count);
        Check(!_screen.GetNode<Control>("%SetHeader").Visible, "All sets have no common ribbon.");

        Press(SetFilters[2]);
        Equal(3, Cards("%PawnGrid").Count);
        Check(_screen.GetNode<Control>("%SetHeader").Visible, "The ribbon names the set.");
        Equal("set.barbarians.name", _screen.GetNode<Label>("%SetName").Text);
        Equal("2/4", _screen.GetNode<Label>("%SetCount").Text);

        // Both filters count: of the three only the Wolf is passive.
        Press(_screen.GetNode("%Filters").GetChild<Button>(1));
        Equal(1, Cards("%PawnGrid").Count);

        Press(SetFilters[0]);
        Press(_screen.GetNode("%Filters").GetChild<Button>(0));
        Equal(15, Cards("%PawnGrid").Count);
        Check(!_screen.GetNode<Control>("%SetHeader").Visible, "The ribbon leaves with the set.");
    }

    [EngineTest]
    public async Task Missing_pawn_shows_its_price()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 1500;
        await OpenAsync();

        var priced = Cards("%PawnGrid").Where(card => card.HasNode("Price")).ToList();
        Equal(1, priced.Count);
        Check(HasText(priced[0], "pawn.trapper.name") && HasText(priced[0], "1\u00a0500"), "The price belongs to the Trapper.");
        Check(_screen.GetNode<Control>("%LockedNote").Visible, "The player must learn where to unlock it.");

        // Bought in the shop, which is another tab.
        _client.OwnedPawns.Add(PawnTypes.Trapper);
        _screen.Visible = false;
        _screen.Visible = true;
        await NextFrameAsync();
        Check(Cards("%PawnGrid").All(card => !card.HasNode("Price")), "The pawn is bought.");
        Check(!_screen.GetNode<Control>("%LockedNote").Visible, "Nothing is left to unlock.");
    }

    [EngineTest]
    public async Task Row_of_sets_moves_with_the_finger_and_lets_the_page_scroll()
    {
        FakeServices.AddMorePawns(_client);
        FakeServices.AddSets(_client);
        await OpenAsync();
        var row = _screen.GetNode<ScrollContainer>("%SetScroll");
        var page = _screen.GetNode<ScrollContainer>("%Content");
        Check(row.GetHScrollBar().MaxValue > row.Size.X, "The sets do not fit the screen, so they have to scroll.");

        await DragAsync(row.GetGlobalRect().GetCenter(), new Vector2(-300, 0));
        Check(row.ScrollHorizontal > 100, $"The row did not follow the finger: {row.ScrollHorizontal}.");
        Equal(0, page.ScrollVertical);
        Check(!_screen.GetNode<Control>("%SetHeader").Visible, "A swipe is not a tap.");

        await DragAsync(row.GetGlobalRect().GetCenter(), new Vector2(0, -300));
        Check(page.ScrollVertical > 100, $"The page did not follow the finger: {page.ScrollVertical}.");
        Check(!_screen.GetNode<Control>("%SetHeader").Visible, "A swipe is not a tap.");

        async Task DragAsync(Vector2 from, Vector2 by)
        {
            const int Steps = 10;
            var view = _screen.GetViewport();
            Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, ButtonMask = MouseButtonMask.Left, Pressed = true, Position = from, GlobalPosition = from });
            Push(new InputEventScreenTouch { Pressed = true, Position = from });
            for (var step = 1; step <= Steps; step++)
            {
                var at = from + by * step / Steps;
                Push(new InputEventMouseMotion { ButtonMask = MouseButtonMask.Left, Position = at, GlobalPosition = at, Relative = by / Steps });
                Push(new InputEventScreenDrag { Position = at, Relative = by / Steps });
                await NextFrameAsync();
            }
            Push(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = from + by, GlobalPosition = from + by });
            Push(new InputEventScreenTouch { Pressed = false, Position = from + by });
            await NextFrameAsync();

            void Push(InputEvent input) => view.PushInput(input, inLocalCoords: true);
        }
    }

    [EngineTest]
    public async Task Pawn_is_swapped_in_by_pointing_at_a_slot()
    {
        await OpenAsync();

        Press(Cards("%PawnGrid")[5]);
        Check(_screen.GetNode<CanvasLayer>("Details").Visible, "A card opens its details.");
        Press(_screen.GetNode<Button>("%Action"));
        Check(IsSwapping, "A full loadout asks for the slot.");
        Press(Places[1]);

        Equal(PawnTypes.Assassin, _client.Stored.Pawns[1]);
        Check(!IsSwapping, "The swap is over.");
    }

    [EngineTest]
    public async Task Incomplete_loadout_is_not_saved_until_it_is_filled()
    {
        await OpenAsync();

        Press(Places[0]);
        Press(_screen.GetNode<Button>("%Action"));
        Equal(0, _client.SaveRequests.Count);
        Equal("ErrorLabel", _screen.GetNode<Label>("%Case/%Status").ThemeTypeVariation.ToString());

        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        Equal(1, _client.SaveRequests.Count);
        Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
    }

    [EngineTest]
    public async Task Failed_load_can_be_repeated()
    {
        _client.Failure = ErrorCode.NoConnection;
        await OpenAsync();
        Equal("error.NoConnection", _screen.GetNode<Label>("%MessageText").Text);

        _client.Failure = null;
        Press(_screen.GetNode<Button>("%RetryLoad"));

        Check(_screen.GetNode<Control>("%Content").Visible, "The loadout must appear after the retry.");
    }

    [EngineTest]
    public async Task Closing_during_a_save_is_safe()
    {
        await OpenAsync();
        var gate = new TaskCompletionSource();
        _client.SaveGate = gate.Task;
        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        Press(Places[3]);

        _screen.Free();
        gate.SetResult();
        await NextFrameAsync();

        Equal(PawnTypes.Trapper, _client.Stored.Pawns[3]);
    }

    [EngineTest]
    public async Task Back_button_is_hidden_in_a_tab()
    {
        await OpenAsync();
        Press(_screen.GetNode<Button>("%Back"));
        Equal(ScreenId.Home, _navigator.Current);
        _screen.Free();

        await OpenAsync();
        Check(!_screen.GetNode<Control>("%Back").Visible, "The menu has its own navigation.");
    }

    [EngineTest]
    public async Task Every_button_and_card_clicks()
    {
        await OpenAsync();
        var click = _screen.GetNode<AudioStreamPlayer>("Click");

        // Runs again after a change, because the cards are then new.
        for (var slot = 0; slot < 2; slot++)
        {
            foreach (var button in _screen.FindChildren("*", nameof(BaseButton), owned: false).Cast<BaseButton>())
            {
                click.Stop();
                button.EmitSignal(BaseButton.SignalName.ButtonDown);
                Check(click.Playing, $"The button {button.Name} is silent.");
            }
            Press(Places[slot]);
            Press(_screen.GetNode<Button>("%Action"));
        }
    }

    [EngineTest]
    public async Task Case_scrolls_away_and_comes_back_for_a_swap()
    {
        // Enough cards to scroll the whole case away.
        FakeServices.AddMorePawns(_client);
        await OpenAsync();
        var scroll = _screen.GetNode<ScrollContainer>("%Content");
        scroll.ScrollVertical = 10000;
        await NextFrameAsync();
        Check(scroll.ScrollVertical > 0, "The whole screen scrolls.");
        Check(_screen.GetNode<Control>("%Case").GlobalPosition.Y < 0, "The case scrolls with the list.");

        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);

        Check(_screen.GetNode<Control>("%Case").GlobalPosition.Y >= 0, "The player must see the places to choose from.");
    }

    [EngineTest]
    public async Task Swap_can_be_cancelled()
    {
        await OpenAsync();

        foreach (var cancel in new Action[] { () => Press(_screen.GetNode<Button>("%Case/%StatusButton")), () => _screen.HandleBackButton() })
        {
            Press(Cards("%PawnGrid")[4]);
            Press(_screen.GetNode<Button>("%Action"));
            Check(IsSwapping, "The swap must start.");
            cancel();
            Check(!IsSwapping, "The swap must end.");
        }
        Equal(0, _client.SaveRequests.Count);
    }

    [EngineTest]
    public async Task Back_button_closes_the_details_first()
    {
        await OpenAsync();
        Press(Cards("%PawnGrid")[4]);

        Check(_screen.HandleBackButton(), "The window takes the press.");
        Check(!_screen.GetNode<CanvasLayer>("Details").Visible, "The window must close.");
        Check(!_screen.HandleBackButton(), "Nothing is left to close.");
    }

    [EngineTest]
    public async Task Failed_save_can_be_repeated()
    {
        await OpenAsync();
        _client.Failure = ErrorCode.NoConnection;
        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        Press(Places[0]);
        Equal("loadout.status.failed", _screen.GetNode<Label>("%Case/%Status").Text);

        _client.Failure = null;
        Press(_screen.GetNode<Button>("%Case/%StatusButton"));

        Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
        Equal("", _screen.GetNode<Label>("%Case/%Status").Text);
    }

    [EngineTest]
    public async Task Second_commander_can_be_chosen()
    {
        var second = new CommanderId("second");
        _client.MoreCommanders.Add(new CommanderDefinition(second, "commander.oracle.name", "commander.oracle.description", 1));
        _client.OwnedCommanders.Add(second);
        await OpenAsync();

        Press(Cards("%CommanderGrid")[1]);
        Press(_screen.GetNode<Button>("%Action"));

        Equal(second, _client.Stored.Commander);
    }

    [EngineTest]
    public async Task Missing_commander_shows_its_price_and_the_chosen_ones_are_marked()
    {
        _client.MoreCommanders.Add(new CommanderDefinition(Commanders.Herald, "commander.herald.name", "commander.herald.description", null));
        _economy.CommanderPrices[Commanders.Herald] = 1000;
        await OpenAsync();

        Equal(4, Cards("%PawnGrid").Count(card => card.HasNode("Chosen")));
        var (oracle, herald) = (Cards("%CommanderGrid")[0], Cards("%CommanderGrid")[1]);
        Check(oracle.HasNode("Chosen") && !oracle.HasNode("Price"), "The commander of the loadout is marked.");
        Check(!herald.HasNode("Chosen") && HasText(herald, "1\u00a0000"), "The other one is for sale.");
    }

    [EngineTest]
    public async Task Cards_react_to_a_finger()
    {
        await OpenAsync();

        foreach (var card in new[] { Places[0], Cards("%PawnGrid")[0], Cards("%CommanderGrid")[0] })
        {
            card.EmitSignal(BaseButton.SignalName.ButtonDown);
            Check(card.Scale.X < 1, $"{card.Name} does not react.");
            card.EmitSignal(BaseButton.SignalName.ButtonUp);
            Equal(Vector2.One, card.Scale);
        }
    }

    /// <summary>From 16:9 with a camera hole and gesture bar to 23:9, as a whole screen and as a tab above the menu's bar, an unfolded phone, a tablet and a window on a computer.</summary>
    [EngineTest]
    public async Task Layout_fits_every_screen_and_language()
    {
        FakeServices.AddMorePawns(_client);
        FakeServices.AddSets(_client);
        PawnTypeId[] pawns = [.. PawnTypes.Mvp, .. _client.MorePawns.Select(pawn => pawn.Id)];
        _client.OwnedPawns.Remove(PawnTypes.Phoenix);
        _economy.Prices[PawnTypes.Phoenix] = 1500;
        foreach (var size in new Vector2I[] { new(1080, 1470), new(1080, 1720), new(1080, 1920), new(1080, 2090), new(1080, 2640), new(1440, 1920), new(1720, 1670), new(3413, 1920) })
            foreach (var locale in new[] { "pl", "en" })
            {
                TranslationServer.SetLocale(locale);
                await OpenAsync(size);
                CheckFits(size, locale);
                foreach (var set in Enumerable.Reverse(SetFilters))
                {
                    Press(set);
                    await NextFrameAsync();
                    CheckFits(size, locale);
                }

                for (var i = 0; i < Cards("%PawnGrid").Count; i++)
                {
                    Press(Cards("%PawnGrid")[i]);
                    await NextFrameAsync();
                    var window = _screen.GetNode<Control>("Details/Center/Window").GetGlobalRect().Grow(1);
                    // In a tab the window covers the whole screen, which has at least 1720 free.
                    Check(size.Y < 1720 || (window.Position.Y >= 48 && window.End.Y <= size.Y + 1), $"{size} {locale}: details {i} do not fit: {window}.");
                    CheckFits(size, locale);
                    if (!_client.OwnedPawns.Contains(pawns[i]) || _client.Stored.Pawns.Contains(pawns[i])) _screen.HandleBackButton();
                    else Press(_screen.GetNode<Button>("%Action"));
                    CheckFits(size, locale);
                }
                _screen.GetParent().Free();
            }
    }

    private void CheckFits(Vector2I size, string locale)
    {
        var where = $"{size.X}x{size.Y} {locale}";
        Check(_screen.Size == size, $"{where}: the screen grew to {_screen.Size}.");
        foreach (var label in _screen.FindChildren("*", "Label", owned: false).Cast<Label>().Where(label => label.IsVisibleInTree()))
        {
            var (inside, outside) = (label.GetGlobalRect(), label.GetParent<Control>().GetGlobalRect().Grow(1));
            Check(inside.Position.X >= outside.Position.X && inside.End.X <= outside.End.X, $"{where}: {label.Text} is too wide: {inside} in {outside}.");
            Check(label.TextOverrunBehavior == TextServer.OverrunBehavior.NoTrimming || label.GetVisibleLineCount() == label.GetLineCount(), $"{where}: {label.Text} is cut off.");
        }
        foreach (var name in new[] { "%Case", "%PawnGrid", "%Filters", "%SetRow" })
        {
            var rect = _screen.GetNode<Control>(name).GetGlobalRect();
            Check(rect.Position.X >= 0 && rect.End.X <= size.X, $"{where}: {name} sticks out: {rect}.");
        }
        Equal(size.X >= 1440 ? 1384 : 1032, (int)_screen.GetNode<Control>("%Filters").Size.X);
        foreach (var button in _screen.FindChildren("*", "Button", owned: false).Cast<Button>().Where(button => button.IsVisibleInTree()))
        {
            var touch = button is TouchButton small ? small.TouchArea.Size : button.Size;
            Check(touch.X >= TouchButton.SmallestTouch && touch.Y >= TouchButton.SmallestTouch, $"{where}: {button.Name} is hard to touch: {touch}.");
        }
    }

    [EngineTest]
    public async Task Rules_unfold_and_fold_again()
    {
        await OpenAsync();
        Press(Cards("%PawnGrid")[0]);
        var rules = _screen.GetNode<Button>("%Rules");
        var description = _screen.GetNode("%Description");
        Equal(1, description.GetChildCount());
        Press(rules);
        Equal("loadout.action.less", rules.Text);
        Press(rules);
        Equal(1, description.GetChildCount());
        Equal("loadout.action.details", rules.Text);
    }

    [EngineTest]
    public async Task Details_stay_clear_of_the_camera_hole_and_system_bars()
    {
        FakeServices.AddMorePawns(_client);
        await OpenAsync(new Vector2I(1080, 1920));
        // The second one is lower than any phone, as if a description were longer: the figure has to get smaller.
        foreach (var safe in new Rect2[] { new(0, 130, 1080, 1660), new(0, 130, 1080, 1580) })
        foreach (var card in Cards("%PawnGrid"))
        {
            _screen.GetNode<DetailsSheet>("Details").SafeArea = _ => safe;
            Press(card);
            Press(_screen.GetNode<Button>("%Rules"));
            await NextFrameAsync();
            await NextFrameAsync();
            Check(safe.Encloses(_screen.GetNode<Control>("%Window").GetGlobalRect()), $"The window is at {_screen.GetNode<Control>("%Window").GetGlobalRect()}.");
            Check(safe.Encloses(_screen.GetNode<Control>("%Close").GetGlobalRect()), "The close button is outside.");
            _screen.HandleBackButton();
        }
    }

    [EngineTest]
    public async Task Touch_just_next_to_a_small_button_counts()
    {
        await OpenAsync();
        var filter = (TouchButton)_screen.GetNode("%Filters").GetChild(1);
        Check(filter._HasPoint(new Vector2(20, -10)), "A touch above the filter is lost.");
        Check(!filter._HasPoint(new Vector2(20, -30)), "The filter takes touches meant for something else.");
    }

    private List<Button> SetFilters => Cards("%SetFilters");

    private bool IsSwapping => _screen.GetNode<Control>("%Case/%Cancel").Visible;

    private List<Button> Places => [.. _screen.GetNode("%Case/%Places").GetChildren().Cast<Button>()];

    private async Task OpenAsync(Vector2I? size = null)
    {
        FakeServices.LoadTexts();
        var window = new SubViewport { Size = size ?? new Vector2I(1080, 1920) };
        AddChild(window);
        _screen = GD.Load<PackedScene>("res://Modules/LoadoutView/LoadoutScreen.tscn").Instantiate<LoadoutScreen>();
        _screen.Initialize(FakeServices.Create(_client, _navigator, _economy));
        window.AddChild(_screen);
        await NextFrameAsync();
    }

    private List<Button> Cards(string container) => [.. _screen.GetNode(container).GetChildren().Cast<Button>()];

    /// <summary>What a tap does: a toggle button also changes its state.</summary>
    private static void Press(Button button)
    {
        Check(button.IsVisibleInTree() && !button.Disabled, $"The button {button.Name} cannot be pressed.");
        if (button.ToggleMode) button.ButtonPressed = true;
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static bool HasText(Node card, string text) =>
        card.FindChildren("*", "Label", owned: false).Cast<Label>().Any(label => label.Text == text);
}
