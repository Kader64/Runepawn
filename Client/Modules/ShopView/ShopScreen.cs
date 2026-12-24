using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.ShopView;

/// <summary>
/// The shop inside a tower: today's offers, the sets and the commanders in one list. Works as a tab of the main menu.
/// </summary>
internal sealed partial class ShopScreen : Control, IScreen, IBackButtonHandler
{
    /// <summary>The strip with the title and the balances.</summary>
    private const float BarHeight = 136;
    /// <summary>The picture of the strip reaches this much below its line.</summary>
    private const float BarEdge = 20;
    private const float LargeCard = 328, SmallCard = 240, Gap = 24, LabelGap = 16;
    private const float WideRibbon = 856, NarrowRibbon = 504;
    private const float BundleWidth = 680, BundleHeight = 136;
    private static readonly Vector2 WindowsSize = new(1080, 398);
    /// <summary>Between the windows and the first ribbon.</summary>
    private const float WindowsGap = 72;
    private static readonly Color Ember = new("f0744a");

    private readonly CancellationTokenSource _closed = new();
    private readonly AudioStreamPlayer _click = new() { Name = "Click", Bus = AudioBuses.Effects };
    private readonly CharacterWindow _character = new() { Name = "Character" };
    private readonly SetWindow _set = new() { Name = "Set" };
    private readonly NewItems _new = new() { Name = "New" };
    private readonly BalancePlate _crowns = new(Currency.Crowns, new Vector2(352, 24));
    private readonly BalancePlate _runes = new(Currency.Runes, new Vector2(704, 24));
    private ShopState _state = null!;
    private ILocalizer _texts = null!;
    private IClientEventBus _events = null!;
    private Label? _timer;

    public void Initialize(IServiceProvider services)
    {
        _state = new ShopState(services.GetRequiredService<ILoadoutClient>(), services.GetRequiredService<IEconomyClient>(), services.GetService<TimeProvider>());
        _texts = services.GetRequiredService<ILocalizer>();
        _events = services.GetRequiredService<IClientEventBus>();
    }

    public override void _Ready()
    {
        _click.Stream = GD.Load<AudioStream>($"{AssetFolders.Sounds}{SoundNames.ButtonPress}.wav");
        AddChild(_click);
        var header = GetNode<Control>("%Header");
        header.AddChild(_crowns);
        header.AddChild(_runes);
        foreach (var window in new OfferWindow[] { _character, _set })
        {
            window.Setup(_texts, AddClick);
            AddChild(window);
        }
        _new.Setup(_state, _texts, AddClick);
        AddChild(_new);
        _new.LoadoutPressed += () => _events.Publish(new TabRequested(ScreenId.Loadout));

        var retry = GetNode<Button>("%Retry");
        retry.Pressed += Load;
        AddClick(retry);
        var clock = new Godot.Timer { WaitTime = 1, Autostart = true };
        clock.Timeout += OnSecond;
        AddChild(clock);

        ItemRectChanged += FitBar;
        FitBar();
        _state.Changed += Render;
        // The balance changes with every match.
        VisibilityChanged += OnVisibilityChanged;
        Load();
    }

    public override void _ExitTree()
    {
        _state.Changed -= Render;
        VisibilityChanged -= OnVisibilityChanged;
        _closed.Cancel();
    }

    public override void _Notification(int what)
    {
        // Nodes translate plain keys themselves. The texts with numbers, and those that have to fit, are made in Render.
        if (what == NotificationTranslationChanged && IsNodeReady()) Render();
    }

    public bool HandleBackButton()
    {
        if (_new.Visible) _new.Close();
        else if (_character.Visible) _character.Close();
        else if (_set.Visible) _set.Close();
        else return false;
        return true;
    }

    private void Load() => _ = _state.LoadAsync(_closed.Token);

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree()) _ = _state.RefreshAsync(_closed.Token);
    }

    private void OnSecond()
    {
        if (!_state.IsLoaded || !IsVisibleInTree()) return;
        if (_state.TimeLeft == TimeSpan.Zero) _ = _state.RefreshAsync(_closed.Token);
        else ShowTime();
    }

    private void ShowTime()
    {
        if (_timer is null || !IsInstanceValid(_timer)) return;
        var left = _state.TimeLeft;
        _timer.Text = left.TotalHours >= 1
            ? _texts.Translate("shop.today.hours", (int)left.TotalHours)
            : _texts.Translate("shop.today.minutes", Math.Max(1, (int)Math.Ceiling(left.TotalMinutes)));
    }

    /// <summary>The strip and the wall also cover the place next to the camera, which App leaves free.</summary>
    private void FitBar()
    {
        var above = Math.Max(0, GlobalPosition.Y);
        var bar = GetNode<Control>("%Bar");
        bar.Position = new Vector2(0, -above);
        bar.Size = new Vector2(Size.X, above + BarHeight + BarEdge);
        var backdrop = GetNode<Control>("%Backdrop");
        backdrop.Position = new Vector2(0, -above);
        backdrop.Size = new Vector2(Size.X, above + Size.Y);
    }

    private void Render()
    {
        GetNode<Control>("%List").Visible = _state.IsLoaded;
        GetNode<Control>("%Message").Visible = !_state.IsLoaded;
        GetNode<Label>("%MessageText").Text = _state.LoadError is { } error ? "error." + error.Code : "shop.loading";
        GetNode<Button>("%Retry").Visible = _state.LoadError is not null;
        _crowns.Visible = _runes.Visible = _state.IsLoaded;
        _crowns.Show(_state.Wallet.Crowns);
        _runes.Show(_state.Wallet.Runes);
        if (!_state.IsLoaded) return;

        var column = GetNode<Container>("%Column");
        Look.Clear(column);
        column.AddChild(TodaySection());
        foreach (var shelf in _state.Sets) column.AddChild(SetSection(shelf));
        if (_state.Commanders.Count > 0) column.AddChild(CommandersSection());
    }

    private Control TodaySection()
    {
        const float chipTop = Plates.RibbonHeight + 8, chipHeight = 76, chipWidth = 450;
        var section = Section("Today", Plates.Ribbon("shop.today", Ember, null, NarrowRibbon));
        var ribbon = section.GetChild<Control>(0);
        ribbon.CustomMinimumSize = new Vector2(ShopPage.ColumnWidth, chipTop + chipHeight);

        var chip = Look.Plate(ThemeVariations.StatusPanel, new Rect2((ShopPage.ColumnWidth - chipWidth) / 2, chipTop, chipWidth, chipHeight + 12));
        chip.AddChild(Look.Picture(Look.Ui(UiNames.IconCooldown), new Rect2(24, 16, 48, 48)));
        _timer = Look.Plain("", ThemeVariations.AccentLabel, new Rect2(88, 0, chipWidth - 104, 80));
        _timer.Name = "Timer";
        chip.AddChild(_timer);
        ribbon.AddChild(chip);
        ShowTime();

        section.AddChild(Windows());
        section.MoveChild(section.GetNode("Windows"), 0);
        var cards = new List<Control> { GiftCard() };
        cards.AddRange(_state.Today.Select(place => PawnCard(place, LargeCard)));
        section.AddChild(Row(cards));
        return section;
    }

    private Control SetSection(SetShelf shelf)
    {
        var section = Section("Set_" + shelf.Set.Id, Plates.Ribbon(shelf.Set.NameKey, new Color(shelf.Set.Color), $"{shelf.Owned}/{PawnSetDefinition.Size}", WideRibbon));
        section.AddChild(Row([.. shelf.Places.Select(place => PawnCard(place, SmallCard, shelf.Set.Id))]));
        if (shelf.Offer is not { } offer) return section;

        var place = new Control { CustomMinimumSize = new Vector2(ShopPage.ColumnWidth, BundleHeight), MouseFilter = MouseFilterEnum.Ignore };
        // The column of the sections keeps 16 between its parts. The button needs 24.
        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_top", (int)(Gap - LabelGap));
        margin.AddChild(place);
        section.AddChild(margin);

        var button = new TouchButton
        {
            Name = "Bundle", ThemeTypeVariation = ThemeVariations.PrimaryButton, MouseFilter = MouseFilterEnum.Pass,
            Position = new Vector2((ShopPage.ColumnWidth - BundleWidth) / 2, 0), Size = new Vector2(BundleWidth, BundleHeight),
        };
        button.AddChild(Look.Line("shop.whole_set", ThemeVariations.SubheadingLabel, new Rect2(48, 0, 370, 124), align: HorizontalAlignment.Left));
        button.AddChild(Look.Picture(Look.Icon(Currency.Runes), new Rect2(BundleWidth - 248, 30, 64, 64)));
        var number = Look.Plain(Look.Number(offer.Runes), ThemeVariations.SubheadingLabel, new Rect2(BundleWidth - 168, 0, 136, 124), 60);
        button.AddChild(number);
        number.Ready += () => number.AddThemeFontOverride("font", number.GetThemeFont("font", ThemeVariations.PriceLabel));
        button.Pressed += () => _set.Open(shelf, offer, Payment(new Price(0, offer.Runes), [Currency.Runes], _set, _ => _state.BuyAsync(offer, _closed.Token)));
        AddClick(button);
        place.AddChild(button);
        return section;
    }

    private Control CommandersSection()
    {
        var section = Section("Commanders", Plates.Ribbon("shop.commanders", Ember, null, NarrowRibbon));
        section.AddChild(Row([.. _state.Commanders.Select(CommanderCard)]));
        return section;
    }

    /// <summary>A ribbon with the parts below it.</summary>
    private static VBoxContainer Section(string name, Control ribbon)
    {
        var section = new VBoxContainer { Name = name, MouseFilter = MouseFilterEnum.Ignore };
        section.AddThemeConstantOverride("separation", (int)LabelGap);
        // The ribbon keeps its width in the middle of a holder, which can also carry something below it.
        var holder = new Control { Name = "Head", CustomMinimumSize = new Vector2(ShopPage.ColumnWidth, Plates.RibbonHeight), MouseFilter = MouseFilterEnum.Ignore };
        ribbon.Position = new Vector2((ShopPage.ColumnWidth - ribbon.Size.X) / 2, 0);
        holder.AddChild(ribbon);
        section.AddChild(holder);
        return section;
    }

    private static HBoxContainer Row(IReadOnlyList<Control> cards)
    {
        var row = new HBoxContainer { Name = "Cards", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", (int)Gap);
        foreach (var card in cards) row.AddChild(card);
        return row;
    }

    /// <summary>The large windows, only at the very top of the shop. They are as wide as a phone, so wider than the column.</summary>
    private static Control Windows()
    {
        var place = new Control { Name = "Windows", CustomMinimumSize = new Vector2(ShopPage.ColumnWidth, WindowsSize.Y + WindowsGap - LabelGap), MouseFilter = MouseFilterEnum.Ignore };
        place.AddChild(Look.Picture(Look.Ui(UiNames.ShopWindows), new Rect2(new Vector2((ShopPage.ColumnWidth - WindowsSize.X) / 2, 0), WindowsSize)));
        return place;
    }

    private CardButton GiftCard()
    {
        var card = CardWithPlate("Gift", CharacterCard.ForThing(Look.Ui(UiNames.Gift), "shop.gift", LargeCard), LargeCard, out var plate);
        if (_state.GiftCrowns is { } crowns)
        {
            var take = new Button { Text = "shop.gift.take", ThemeTypeVariation = ThemeVariations.PrimaryButton, MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None };
            take.AddThemeFontSizeOverride("font_size", 60);
            // The frame of the theme is made for a higher button, so a lower one is a scaled button.
            const float scale = 0.7f;
            (take.Position, take.Size, take.Scale) = (plate.Position, plate.Size / scale, Vector2.One * scale);
            card.AddChild(take);
            card.AddChild(GiftAmount(crowns));
            card.Disabled = _state.IsBusy;
            card.Pressed += () => _ = _state.TakeGiftAsync(_closed.Token);
        }
        else
        {
            card.AddChild(Plates.Status(plate, "shop.gift.taken", PlateStatus.Owned));
            card.Disabled = true;
        }
        return card;
    }

    /// <summary>What is in the gift, in the window of its card.</summary>
    private static Control GiftAmount(int crowns)
    {
        var amount = new Control { Position = new Vector2(LargeCard - 172, 24), MouseFilter = MouseFilterEnum.Ignore };
        var plate = Look.Plate(ThemeVariations.CrownsPanel, new Rect2(0, 0, 148, 72));
        plate.AddChild(Look.Picture(Look.Icon(Currency.Crowns), new Rect2(12, 12, 48, 48)));
        plate.AddChild(Look.Plain(Look.Number(crowns), ThemeVariations.BalanceLabel, new Rect2(68, 0, 72, 72), 44));
        amount.AddChild(plate);
        return amount;
    }

    private CardButton PawnCard(PawnPlace place, float width, PawnSetId? set = null)
    {
        set ??= place.Pawn is { } shown ? _state.ShelfOf(shown.Id)?.Set.Id : null;
        if (place.Pawn is not { } pawn)
        {
            var coming = CardWithPlate("Coming", CharacterCard.ForComing(set!.Value, place.NameKey, width), width, out var soon);
            coming.AddChild(Plates.Status(soon, "ui.status.coming", PlateStatus.Coming));
            coming.Disabled = true;
            return coming;
        }

        var card = CardWithPlate("Pawn_" + pawn.Id, CharacterCard.ForPawn(pawn, set, width, dark: place.IsOwned), width, out var plate);
        AddPrice(card, plate, place.IsOwned, place.Offer?.Price, width == LargeCard ? place.Offer?.RegularCrowns : null);
        card.Pressed += () => _character.Open(pawn, _state.ShelfOf(pawn.Id)?.Set,
            Options(place.IsOwned, place.Offer?.Price, currency => _state.BuyAsync(place.Offer!, currency, _closed.Token)));
        return card;
    }

    private CardButton CommanderCard(CommanderPlace place)
    {
        var card = CardWithPlate("Commander_" + place.Commander.Id, CharacterCard.ForCommander(place.Commander, LargeCard, dark: place.IsOwned), LargeCard, out var plate);
        AddPrice(card, plate, place.IsOwned, place.Offer?.Price, null);
        card.Pressed += () => _character.Open(place.Commander,
            Options(place.IsOwned, place.Offer?.Price, currency => _state.BuyAsync(place.Offer!, currency, _closed.Token)));
        return card;
    }

    /// <param name="price"><c>null</c> when the character is not for sale.</param>
    private CharacterOptions Options(bool isOwned, Price? price, Func<Currency, Task<(Bought? Bought, Error? Error)>> buy) =>
        isOwned ? new(Note: "ui.buy.owned", IsGoodNote: true)
        : price is null ? new(Note: "ui.status.coming")
        : new(Payment: Payment(price, Ui.Payment.Both, _character, buy));

    /// <summary>After a purchase the window gives way to the page with what is new.</summary>
    private Payment Payment(Price price, IReadOnlyList<Currency> currencies, OfferWindow window, Func<Currency, Task<(Bought? Bought, Error? Error)>> buy) =>
        new(price, _state.Wallet, currencies, async currency =>
        {
            var (bought, error) = await buy(currency);
            if (bought is not null && !_closed.IsCancellationRequested)
            {
                window.Visible = false;
                _new.Open(bought);
            }
            return error;
        });

    private void AddPrice(CardButton card, Rect2 plate, bool isOwned, Price? price, int? regular) => card.AddChild(
        isOwned ? Plates.Status(plate, "shop.owned", PlateStatus.Owned)
        : price is null ? Plates.Status(plate, "ui.status.coming", PlateStatus.Coming)
        : Plates.Price(plate, Currency.Crowns, price.Crowns, regular, _state.Missing(Currency.Crowns, price.Crowns) == 0));

    /// <param name="plate">Where the price goes.</param>
    private CardButton CardWithPlate(string name, CharacterCard card, float width, out Rect2 plate)
    {
        var height = CharacterCard.HeightFor(width);
        plate = new Rect2(0, height + LabelGap, width, Plates.Height);
        var button = new CardButton { Name = name, CustomMinimumSize = new Vector2(width, plate.End.Y) };
        button.AddChild(card);
        AddClick(button);
        return button;
    }

    /// <summary>The menu does not add its own click to the buttons of a mounted tab.</summary>
    private void AddClick(BaseButton button) => button.ButtonDown += () => _click.Play();
}
