using Godot;
using Runepawn.Client.LoadoutView;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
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
        Equal(4, Cards("%PawnGrid").Count);
        Check(_screen.GetNode<Control>("%SetHeader").Visible, "The ribbon names the set.");
        Equal("set.barbarians.name", _screen.GetNode<Label>("%SetHeader/Ribbon/Name").Text);
        Equal("3/4", _screen.GetNode<Label>("%SetHeader/Ribbon/Count").Text);

        // Both filters count: only the Wolf and the Shaman are passive.
        Press(_screen.GetNode("%Filters").GetChild<Button>(1));
        Equal(2, Cards("%PawnGrid").Count);

        Press(SetFilters[0]);
        Press(_screen.GetNode("%Filters").GetChild<Button>(0));
        Equal(18, Cards("%PawnGrid").Count);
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

        // Bought in the shop, which is another tab.
        _client.OwnedPawns.Add(PawnTypes.Trapper);
        _screen.Visible = false;
        _screen.Visible = true;
        await NextFrameAsync();
        Check(Cards("%PawnGrid").All(card => !card.HasNode("Price")), "The pawn is bought.");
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

        // Slanted movements go one way only.
        var (across, down) = (row.ScrollHorizontal, page.ScrollVertical);
        await DragAsync(row.GetGlobalRect().GetCenter(), new Vector2(-200, 120));
        Check(row.ScrollHorizontal > across, "The row did not follow the finger.");
        Equal(down, page.ScrollVertical);
        across = row.ScrollHorizontal;
        await DragAsync(row.GetGlobalRect().GetCenter(), new Vector2(-120, -200));
        Check(page.ScrollVertical > down, "The page did not follow the finger.");
        Equal(across, row.ScrollHorizontal);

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
        Check(Details.Visible, "A card opens its details.");
        Press(Action);
        Check(IsSwapping, "A full loadout asks for the slot.");
        Press(Places[1]);

        Equal(PawnTypes.Assassin, _client.Stored.Pawns[1]);
        Check(!IsSwapping, "The swap is over.");
    }

    [EngineTest]
    public async Task Tab_opens_another_loadout()
    {
        await OpenAsync();
        Equal(3, Tabs.Count);

        Press(Tabs[1]);
        Press(Cards("%PawnGrid")[4]);
        Press(Action);
        Press(Places[0]);
        Equal(2, _client.Number);
        Check(HasText(Places[0], "pawn.trapper.name"), "The second loadout has the Trapper.");

        Press(Tabs[0]);
        Equal(1, _client.Number);
        Check(HasText(Places[0], "pawn.wolf.name"), "The first loadout keeps the Wolf.");
    }

    [EngineTest]
    public async Task Removed_commander_leaves_an_empty_place_that_leads_to_the_list()
    {
        FakeServices.AddMorePawns(_client);
        await OpenAsync();
        var lid = _screen.GetNode<Button>("%Case/%Lid");

        Press(lid);
        Press(Action);
        Check(_client.Stored.Commander is null, "The server must know that the commander is gone.");
        Equal("loadout.no_commander", _screen.GetNode<Label>("%Case/%CommanderName").Text);
        Equal("loadout.status.missing_commander", _screen.GetNode<Label>("%Case/%Status").Text);

        // The list of a single commander has only now appeared.
        await NextFrameAsync();
        Press(lid);
        Check(!Details.Visible, "There is nobody to describe.");
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        Check(_screen.GetViewport().GetVisibleRect().Encloses(Cards("%CommanderGrid")[0].GetGlobalRect()), "The player must see the commanders.");

        Press(Cards("%CommanderGrid")[0]);
        Press(Action);
        Equal(Commanders.Oracle, _client.Stored.Commander);
    }

    [EngineTest]
    public async Task Empty_place_is_as_large_as_a_card()
    {
        await OpenAsync();
        var card = Places[0].GetChildren().OfType<CharacterCard>().Single().GetGlobalRect();

        Press(Places[0]);
        Press(Action);

        var recess = Places[0].GetChildren().OfType<TextureRect>().Single(picture => picture.Visible).GetGlobalRect();
        Check(recess.Position.IsEqualApprox(card.Position) && (recess.Size - card.Size).Abs() < Vector2.One, $"The place is {recess} and the card {card}.");
    }

    [EngineTest]
    public async Task Incomplete_loadout_is_saved_and_can_be_filled()
    {
        await OpenAsync();

        Press(Places[0]);
        Press(Action);
        Equal(3, _client.Stored.Pawns.Count);
        Equal("ErrorLabel", _screen.GetNode<Label>("%Case/%Status").ThemeTypeVariation.ToString());

        Press(Cards("%PawnGrid")[4]);
        Press(Action);
        Equal(2, _client.SaveRequests.Count);
        Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
    }

    [EngineTest]
    public async Task Failed_load_can_be_repeated()
    {
        _client.Failure = ErrorCode.NoConnection;
        await OpenAsync();
        Equal("error.NoConnection", _screen.GetNode<Label>("%Message/Text").Text);

        _client.Failure = null;
        Press(_screen.GetNode<Button>("%Message/Retry"));

        Check(_screen.GetNode<Control>("%Content").Visible, "The loadout must appear after the retry.");
    }

    [EngineTest]
    public async Task Closing_during_a_save_is_safe()
    {
        await OpenAsync();
        var gate = new TaskCompletionSource();
        _client.SaveGate = gate.Task;
        Press(Cards("%PawnGrid")[4]);
        Press(Action);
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
    public async Task Buttons_click_and_characters_are_silent()
    {
        await OpenAsync();
        var click = _screen.GetNode<AudioStreamPlayer>("Click");

        foreach (var card in new[] { Places[0], Cards("%PawnGrid")[0], _screen.GetNode<Button>("%Case/%Lid") })
        {
            Press(card);
            Check(!click.Playing, $"The card {card.Name} must be silent.");
            _screen.HandleBackButton();
        }
        Press(_screen.GetNode("%Filters").GetChild<Button>(1));
        Check(click.Playing, "The filter is silent.");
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
        Press(Action);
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
            Press(Action);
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
        Check(!Details.Visible, "The window must close.");
        Check(!_screen.HandleBackButton(), "Nothing is left to close.");
    }

    [EngineTest]
    public async Task Failed_save_can_be_repeated()
    {
        await OpenAsync();
        _client.Failure = ErrorCode.NoConnection;
        Press(Cards("%PawnGrid")[4]);
        Press(Action);
        Press(Places[0]);
        Equal("loadout.status.failed", _screen.GetNode<Label>("%Case/%Status").Text);

        _client.Failure = null;
        Press(_screen.GetNode<Button>("%Case/%StatusButton"));

        Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
        Equal("loadout.commander", _screen.GetNode<Label>("%Case/%Status").Text);
    }

    [EngineTest]
    public async Task Second_commander_can_be_chosen()
    {
        var second = new CommanderId("second");
        _client.MoreCommanders.Add(new CommanderDefinition(second, "commander.oracle.name", "commander.oracle.description", 1));
        _client.OwnedCommanders.Add(second);
        await OpenAsync();

        Press(Cards("%CommanderGrid")[1]);
        Press(Action);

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
    public async Task Missing_pawn_is_bought_and_added_in_the_same_window()
    {
        _client.OwnedPawns.Remove(PawnTypes.Trapper);
        _economy.Prices[PawnTypes.Trapper] = 500;
        _economy.Wallet = new Wallet(700, 10);
        await OpenAsync();

        Press(Cards("%PawnGrid")[4]);
        Equal("700", Details.GetNode<BalancePlate>("Balances/Crowns").Text);
        Press(Price(Currency.Runes));
        Equal(0, _economy.Purchases);
        Press(Price(Currency.Crowns));
        await NextFrameAsync();

        Check(New.Visible && !Details.Visible, "The new pawn must be shown, as in the shop.");
        Check(New.FindChild("Action", owned: false) is null, "The player is already in the loadout.");
        Press((Button)New.FindChild("Back", owned: false));
        Check(!New.Visible, "The page must close.");
        Check(Details.Visible && !Details.GetNode<Control>("Balances").Visible, "The window now shows what to do with the pawn.");
        Check(!Cards("%PawnGrid")[4].HasNode("Price"), "The card in the list is bright.");
        Press(Action);
        Check(IsSwapping, "The new pawn can be used at once.");
    }

    [EngineTest]
    public async Task Window_stays_in_the_middle_after_a_purchase()
    {
        FakeServices.AddMorePawns(_client);
        foreach (var pawn in _client.OwnedPawns.ToList()) _economy.Prices[pawn] = 1;
        _client.OwnedPawns.Clear();
        _economy.Wallet = new Wallet(1000, 1000);
        await OpenAsync(new Vector2I(1080, 2340));
        for (var i = 0; i < Cards("%PawnGrid").Count; i++)
        {
            Press(Cards("%PawnGrid")[i]);
            if (i % 2 == 0) Press(Find<Button>("Details"));
            await NextFrameAsync();
            // The answer of a server comes some frames later.
            _economy.PurchaseGate = Task.Delay(30);
            Press(Price(Currency.Crowns));
            await ToSignal(GetTree().CreateTimer(0.15), SceneTreeTimer.SignalName.Timeout);

            Check(New.Visible, "The new pawn must be shown.");
            _screen.HandleBackButton();
            await NextFrameAsync();
            Check(Details.FindChildren("Action", owned: false).Count == 1, "The pawn was not bought.");
            var frame = Details.Frame.GetGlobalRect();
            var (above, below) = (frame.Position.Y - 60, 2340 - 16 - frame.End.Y);
            Check(above > 0 && Math.Abs(above - below) <= 1, $"The window is at {frame}.");
            _screen.HandleBackButton();
        }
    }

    [EngineTest]
    public async Task Missing_commander_is_bought_and_chosen()
    {
        _client.MoreCommanders.Add(new CommanderDefinition(Commanders.Herald, "commander.herald.name", "commander.herald.description", null));
        _economy.CommanderPrices[Commanders.Herald] = 1000;
        _economy.Wallet = new Wallet(0, 100);
        await OpenAsync();

        Press(Cards("%CommanderGrid")[1]);
        Press(Price(Currency.Runes));
        await NextFrameAsync();
        Check(New.Visible, "The new commander must be shown.");
        _screen.HandleBackButton();
        Press(Action);

        Equal(Commanders.Herald, _client.Stored.Commander);
    }

    [EngineTest]
    public async Task List_pulled_past_its_end_springs_back()
    {
        FakeServices.AddMorePawns(_client);
        await OpenAsync();
        var list = _screen.GetNode<SpringScroll>("%Content");
        list.ScrollVertical = 100_000;
        await NextFrameAsync();
        var finger = list.GetGlobalRect().GetCenter();

        Send(new InputEventMouseButton { Position = finger, GlobalPosition = finger, ButtonIndex = MouseButton.Left, Pressed = true });
        for (var i = 1; i <= 10; i++)
            Send(new InputEventMouseMotion { Position = finger - new Vector2(0, 40 * i), GlobalPosition = finger - new Vector2(0, 40 * i), ButtonMask = MouseButtonMask.Left });
        Check(list.Pull is > 0 and < SpringScroll.Reach, $"The list must follow the finger: {list.Pull}.");

        Send(new InputEventMouseButton { Position = finger, GlobalPosition = finger, ButtonIndex = MouseButton.Left, Pressed = false });
        await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
        Equal(0f, list.Pull);

        void Send(InputEvent input) => _screen.GetViewport().PushInput(input, inLocalCoords: true);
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
                    var window = Details.Frame.GetGlobalRect().Grow(1);
                    // In a tab the window covers the whole screen, which has at least 1720 free.
                    Check(size.Y < 1720 || (window.Position.Y >= 48 && window.End.Y <= size.Y + 1), $"{size} {locale}: details {i} do not fit: {window}.");
                    CheckFits(size, locale);
                    if (!_client.OwnedPawns.Contains(pawns[i]) || _client.Stored.Pawns.Contains(pawns[i])) _screen.HandleBackButton();
                    else Press(Action);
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
        var rules = Find<Button>("Details");
        var description = Find<Node>("Description");
        Equal(1, description.GetChildCount());
        Press(rules);
        Check(description.GetChildCount() > 1, "The rules must unfold.");
        Press(rules);
        Equal(1, description.GetChildCount());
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
            Details.SafeArea = _ => safe;
            Press(card);
            Press(Find<Button>("Details"));
            await NextFrameAsync();
            await NextFrameAsync();
            Check(safe.Encloses(Details.Frame.GetGlobalRect()), $"The window is at {Details.Frame.GetGlobalRect()}.");
            Check(safe.Encloses(Details.GetNode<Control>("Close").GetGlobalRect()), "The close button is outside.");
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

    private List<Button> Tabs => Cards("%Case/%Tabs");
    private List<Button> SetFilters => Cards("%SetFilters");

    private CharacterWindow Details => _screen.GetNode<CharacterWindow>("Details");
    private NewItems New => _screen.GetNode<NewItems>("New");
    private PriceButton Price(Currency currency) => Details.FindChildren(currency.ToString(), "Button", owned: false).OfType<PriceButton>().Single();
    private Button Action => Find<Button>("Action");
    private T Find<T>(string name) where T : Node => Details.FindChildren(name, owned: false).OfType<T>().Single();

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
