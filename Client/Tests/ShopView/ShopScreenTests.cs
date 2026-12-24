using Godot;
using Runepawn.Client.App;
using Runepawn.Client.ShopView;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.ShopView;

internal sealed partial class ShopScreenTests : EngineTestCase
{
    private readonly FakeShop _shop = new();
    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));
    private ShopScreen _screen = null!;

    [EngineTest]
    public async Task Shows_the_offers_and_the_balances()
    {
        await OpenAsync();

        Equal("1\u00a0250", _screen.GetNode<BalancePlate>("%Header/Content/Crowns").Text);
        Equal("400", _screen.GetNode<BalancePlate>("%Header/Content/Runes").Text);
        Equal(7, Column.GetChildCount());
        Equal(3, Cards("Today").Count);
        Equal(4, Cards("Set_mages").Count);
        Check(Cards("Set_mages")[2].Disabled, "A pawn that comes later opens nothing.");
        Check(Bundle("Set_mages") is null && Bundle("Set_mythical") is not null, "One missing pawn needs no offer for the set.");
    }

    [EngineTest]
    public async Task Pawn_is_bought_in_the_window()
    {
        await OpenAsync();
        var asked = new List<ScreenId>();
        using var subscription = _events.Subscribe<TabRequested>(e => asked.Add(e.Tab));

        Press(Cards("Today")[1]);
        Check(Purchase.Visible, "The window must be open.");
        Equal(0, _shop.Purchases);
        Press(Price(Currency.Crowns));
        await NextFrameAsync();

        Check(!Purchase.Visible && New.Visible, "The new pawn must be shown.");
        Check(_shop.OwnedPawns.Contains(PawnTypes.Alchemist), "The pawn must be bought.");
        Equal("450", _screen.GetNode<BalancePlate>("%Header/Content/Crowns").Text);

        Press((Button)New.FindChild("ToLoadout", owned: false));
        Check(!New.Visible, "The page must close.");
        Equal(ScreenId.Loadout, asked.Single());
    }

    [EngineTest]
    public async Task Price_that_is_too_high_says_why_and_buys_nothing()
    {
        _shop.Wallet = new(700, 400);
        await OpenAsync();
        Press(Cards("Today")[1]);

        Check(Price(Currency.Crowns).IsBlocked && !Price(Currency.Runes).IsBlocked, "Only runes are enough.");
        Check(Note.Text.Contains("100"), $"The window must say how much is missing: {Note.Text}.");
        var plate = Purchase.GetNode<BalancePlate>("Balances/Crowns");
        Equal("700", plate.Text);

        Press(Price(Currency.Crowns));
        Check(plate.Modulate != Colors.White, "The balance must show why.");
        Equal(0, _shop.Purchases);
        Check(Purchase.Visible, "The window stays open.");
        var place = Price(Currency.Crowns).Position;
        await UntilAsync(() => plate.Modulate == Colors.White && plate.Scale == Vector2.One, "The balance must calm down.");
        Equal(place, Price(Currency.Crowns).Position);
    }

    [EngineTest]
    public async Task Failed_purchase_can_be_repeated_and_a_changed_price_cannot()
    {
        await OpenAsync();
        Press(Cards("Today")[1]);
        _shop.PurchaseFailure = ErrorCode.NoConnection;
        Press(Price(Currency.Crowns));
        await NextFrameAsync();
        Equal("error.NoConnection", Note.Text);
        Check(!Price(Currency.Crowns).Disabled, "The button must work again.");

        _shop.PurchaseFailure = ErrorCode.PriceChanged;
        Press(Price(Currency.Crowns));
        await NextFrameAsync();
        Equal("error.PriceChanged", Note.Text);
        Check(Price(Currency.Crowns).Disabled, "The old price must not be paid.");
    }

    [EngineTest]
    public async Task Owned_pawn_opens_without_prices()
    {
        await OpenAsync();
        Press(Cards("Set_mythical")[0]);
        Check(Purchase.Visible && !Purchase.FindChildren("*", "Button", owned: false).OfType<PriceButton>().Any() && !Purchase.GetNode<Control>("Balances").Visible, "An owned pawn is not for sale.");
    }

    [EngineTest]
    public async Task Whole_set_is_bought_for_runes()
    {
        await OpenAsync();
        Press(Bundle("Set_mythical")!);
        Check(Purchase.FindChild("Buttons", owned: false).GetChildCount() == 1, "A set costs only runes.");
        Press(Price(Currency.Runes));
        await NextFrameAsync();

        Check(New.FindChild("Bonus", owned: false) is not null, "The runes for the whole set must be shown.");
        Equal("130", _screen.GetNode<BalancePlate>("%Header/Content/Runes").Text);
    }

    [EngineTest]
    public async Task Gift_is_taken_with_one_touch()
    {
        await OpenAsync();
        Press(Cards("Today")[0]);
        await NextFrameAsync();
        Equal(1280, _shop.Wallet.Crowns);
        Check(Cards("Today")[0].Disabled, "The gift is taken once.");
    }

    [EngineTest]
    public async Task Back_button_closes_what_is_open()
    {
        await OpenAsync();
        Check(!_screen.HandleBackButton(), "Nothing is open.");
        Press(Cards("Today")[1]);
        Check(_screen.HandleBackButton() && !Purchase.Visible, "Back must close the window.");
    }

    [EngineTest]
    public async Task Failed_load_can_be_repeated()
    {
        _shop.Failure = ErrorCode.NoConnection;
        await OpenAsync();
        Equal("error.NoConnection", _screen.GetNode<Label>("%Message/Text").Text);
        _shop.Failure = null;
        Press(_screen.GetNode<Button>("%Message/Retry"));
        await NextFrameAsync();
        Check(_screen.GetNode<Control>("%List").Visible, "The shop must be open.");
    }

    [EngineTest]
    public async Task List_is_read_again_when_the_tab_opens_and_keeps_its_place()
    {
        await OpenAsync();
        List.ScrollVertical = 900;
        await NextFrameAsync();
        var reads = _shop.ShopReads;
        _screen.Visible = false;
        _screen.Visible = true;
        await NextFrameAsync();
        await NextFrameAsync();
        Equal(reads + 1, _shop.ShopReads);
        Equal(900, List.ScrollVertical);
    }

    [EngineTest]
    public async Task List_pulled_past_its_end_springs_back()
    {
        await OpenAsync();
        List.ScrollVertical = 100_000;
        await NextFrameAsync();
        var end = List.ScrollVertical;
        var page = _screen.GetNode<ShopPage>("%Page");

        var finger = List.GetGlobalRect().GetCenter();
        // On a phone Godot makes the same events from the first finger.
        Send(new InputEventMouseButton { Position = finger, ButtonIndex = MouseButton.Left, Pressed = true });
        for (var i = 1; i <= 10; i++) Send(new InputEventMouseMotion { Position = finger - new Vector2(0, 40 * i), ButtonMask = MouseButtonMask.Left });
        Check(page.Shift is < 0 and > -SpringScroll.Reach, $"The list must follow the finger: {page.Shift}.");

        Send(new InputEventMouseButton { Position = finger - new Vector2(0, 400), ButtonIndex = MouseButton.Left, Pressed = false });
        await UntilAsync(() => page.Shift == 0, "The list must return.");
        Equal(end, List.ScrollVertical);
    }

    [EngineTest]
    public async Task Everything_fits_on_every_phone()
    {
        var problems = new List<string>();
        foreach (var locale in new[] { "en", "pl" })
        {
            TranslationServer.SetLocale(locale);
            await OpenAsync();
            foreach (var width in new[] { 1080, 1440 })
            {
                _screen.Size = new Vector2(width, 1470);
                await NextFrameAsync();
                await NextFrameAsync();
                CheckTexts(_screen.GetNode("%Column"), $"{locale} {width}", problems);
            }
            foreach (var button in new BaseButton[] { Cards("Today")[1], Cards("Set_doom")[1], Cards("Commanders")[1], Bundle("Set_mythical")! })
            {
                Press(button);
                await NextFrameAsync();
                await NextFrameAsync();
                CheckTexts(Purchase, $"{locale} {button.Name}", problems);
                var frame = Purchase.GetNode<Control>("Center/Frame").Size;
                // The lowest phone, 1720, without the cross above the frame.
                if (frame.X > 1080 || frame.Y > 1660) problems.Add($"{locale} {button.Name}: the window is too large, {frame}");
                Purchase.Close();
            }
            _screen.QueueFree();
            await NextFrameAsync();
        }
        TranslationServer.SetLocale("en");
        Check(problems.Count == 0, string.Join("\n", problems));
    }

    private static void CheckTexts(Node root, string where, List<string> problems)
    {
        foreach (var label in root.FindChildren("*", "Label", owned: false).Cast<Label>().Where(label => label.IsVisibleInTree()))
        {
            var size = label.GetThemeFontSize("font_size");
            var text = label.GetThemeFont("font").GetStringSize(label.Tr(label.Text), fontSize: size);
            if (label.AutowrapMode == TextServer.AutowrapMode.Off && text.X > label.Size.X + 1) problems.Add($"{where}: \"{label.Tr(label.Text)}\" is wider than its place, {text.X} > {label.Size.X}");
        }
    }

    private Control Column => _screen.GetNode<Control>("%Column");
    private ScrollContainer List => _screen.GetNode<ScrollContainer>("%List");
    /// <summary>The window that is open, or the one of a character.</summary>
    private OfferWindow Purchase => _screen.GetNode<OfferWindow>("Set") is { Visible: true } set ? set : _screen.GetNode<OfferWindow>("Character");
    private NewItems New => _screen.GetNode<NewItems>("New");
    private Label Note => (Label)Purchase.FindChild("Note", owned: false);

    private List<CardButton> Cards(string section) => [.. Column.GetNode(section).FindChildren("*", "Button", owned: false).OfType<CardButton>()];
    private Button? Bundle(string section) => Column.GetNode(section).FindChild("Bundle", owned: false) as Button;
    private PriceButton Price(Currency currency) => Purchase.FindChildren(currency.ToString(), "Button", owned: false).OfType<PriceButton>().Single();

    private static void Press(BaseButton button)
    {
        Check(!button.Disabled, $"{button.Name} cannot be pressed.");
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private void Send(InputEvent input) => GetViewport().PushInput(input, inLocalCoords: true);

    private async Task UntilAsync(Func<bool> condition, string message)
    {
        var deadline = Time.GetTicksMsec() + 5000;
        while (!condition())
        {
            Check(Time.GetTicksMsec() < deadline, message);
            await NextFrameAsync();
        }
    }

    private async Task OpenAsync()
    {
        _screen = ShopHarness.Create(_shop, _events);
        AddChild(_screen);
        _screen.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _screen.Size = new Vector2(1080, 1670);
        await NextFrameAsync();
        await NextFrameAsync();
    }
}
