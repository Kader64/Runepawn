using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.ShopView;

/// <summary>
/// Window over the whole screen that shows what is for sale and takes the payment. The two buttons with the prices are the
/// confirmation, so nothing is bought with a single touch in the list.
/// </summary>
internal sealed partial class PurchaseWindow : CanvasLayer
{
    private const float Width = 960, Inner = 864;
    private const float AlcoveHeight = 460;
    private const float PriceHeight = 164;
    private static readonly Color Fact = new("e4d9f7");
    private static readonly Color Gold = new("ffc85c");

    private readonly PanelContainer _frame = new() { Name = "Frame", ThemeTypeVariation = ThemeVariations.SheetPanel, CustomMinimumSize = new Vector2(Width, 0) };
    private readonly VBoxContainer _rows = new() { Name = "Rows", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly TouchButton _close = new() { Name = "Close", ThemeTypeVariation = ThemeVariations.CloseButton, Size = new Vector2(126, 126) };
    private ShopState _state = null!;
    private ILocalizer _texts = null!;
    private Action<BaseButton> _addClick = null!;
    private Label _note = null!;

    /// <summary>Raised after the window has closed.</summary>
    public event Action<Bought>? Finished;

    public void Setup(ShopState state, ILocalizer texts, Action<BaseButton> addClick) => (_state, _texts, _addClick) = (state, texts, addClick);

    public override void _Ready()
    {
        Layer = 10;
        Visible = false;
        var shade = new ColorRect { Name = "Shade", Color = new Color(0.063f, 0.031f, 0.125f, 0.74f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shade.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) Close();
        };

        var center = new CenterContainer { Name = "Center", MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(_frame);
        _rows.AddThemeConstantOverride("separation", 16);
        _frame.AddChild(_rows);

        AddChild(_close);
        _close.AddChild(Look.Picture(Look.Ui(UiNames.IconClose), new Rect2(37, 34, 52, 52)));
        _close.Pressed += Close;
        _addClick(_close);
        // On the corner of the frame.
        _frame.ItemRectChanged += () => _close.Position = _frame.GlobalPosition + new Vector2(Width - 104, -22);
    }

    /// <summary>The menu under the window must not take a swipe for a change of tabs.</summary>
    public override void _Input(InputEvent input)
    {
        if (Visible && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    public void Close()
    {
        if (!_state.IsBusy) Visible = false;
    }

    public void Open(PawnPlace place, SetShelf? shelf)
    {
        var pawn = place.Pawn!;
        var ability = pawn.Ability;
        Start(Look.CardLayer(CardNames.Figure(pawn.Id)), pawn.NameKey, shelf?.Set);
        AddAbility(ability.NameKey, Look.Icon(ability), Limit("shop.tag.charges", ability.Kind == AbilityKind.Passive, ability.Uses, ability.CooldownTurns), ability.DescriptionKey);
        AddPayment(place.IsOwned, place.Offer?.Price, currency => _state.BuyAsync(place.Offer!, currency));
    }

    public void Open(CommanderPlace place)
    {
        var commander = place.Commander;
        Start(Look.CardLayer(CardNames.Figure(commander.Id)), commander.NameKey, null);
        AddAbility("shop.commander", Look.Icon(commander),
            Limit("shop.tag.charges_match", commander is { Uses: null, CooldownTurns: null }, commander.Uses, commander.CooldownTurns), commander.DescriptionKey);
        AddPayment(place.IsOwned, place.Offer?.Price, currency => _state.BuyAsync(place.Offer!, currency));
    }

    /// <summary>All missing pawns of a set.</summary>
    public void Open(SetShelf shelf, SetOffer offer)
    {
        Start(null, shelf.Set.NameKey, null);
        var pawns = shelf.Places.Where(place => place.Pawn is { } pawn && offer.Pawns.Contains(pawn.Id)).Select(place => place.Pawn!).ToList();
        const float gap = 24;
        var width = Math.Min(240, (Inner - gap * (pawns.Count - 1)) / pawns.Count);
        var row = new HBoxContainer { Name = "Cards", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", (int)gap);
        foreach (var pawn in pawns)
        {
            var place = new Control { CustomMinimumSize = new Vector2(width, Card.HeightFor(width)), MouseFilter = Control.MouseFilterEnum.Ignore };
            place.AddChild(Card.ForPawn(pawn, shelf.Set.Id, owned: false, width));
            row.AddChild(place);
        }
        _rows.AddChild(Padded(row, top: 8));
        AddText("shop.buy.set", ThemeVariations.NoteLabel, 46, Fact, HorizontalAlignment.Center);
        AddText(_texts.Translate("shop.buy.separately", Look.Number(offer.RegularRunes)), ThemeVariations.AccentLabel, 46, Gold, HorizontalAlignment.Center);
        AddPayment(false, new Price(0, offer.Runes), _ => _state.BuyAsync(offer), onlyRunes: true);
    }

    /// <param name="figure"><c>null</c> for a set, which shows its cards instead.</param>
    private void Start(Texture2D? figure, string name, PawnSetDefinition? set)
    {
        Look.Clear(_rows);
        if (figure is not null) _rows.AddChild(Alcove(figure, set));
        var title = Look.Line(name, ThemeVariations.HeadingLabel, new Rect2(0, 0, Inner, 104), 92);
        title.Name = "Name";
        title.CustomMinimumSize = new Vector2(Inner, 104);
        _rows.AddChild(title);
        Look.Fit(title, 92);
        Visible = true;
    }

    /// <summary>The character in front of the view from the menu, with the name of its set on the lower edge.</summary>
    private static Control Alcove(Texture2D figure, PawnSetDefinition? set)
    {
        const float chipHeight = 72;
        var alcove = new Control { Name = "Alcove", CustomMinimumSize = new Vector2(Inner, AlcoveHeight + (set is null ? 0 : chipHeight / 2)), MouseFilter = Control.MouseFilterEnum.Ignore };
        var view = new Alcove(figure) { Size = new Vector2(Inner, AlcoveHeight) };
        alcove.AddChild(view);
        if (set is null) return alcove;

        const float chipWidth = 440;
        var place = new Rect2((Inner - chipWidth) / 2, AlcoveHeight - chipHeight / 2, chipWidth, chipHeight);
        var chip = new ColorPlate(new Color(set.Color)) { Position = place.Position, Size = place.Size };
        var label = Look.Line(set.NameKey, ThemeVariations.SubheadingLabel, new Rect2(16, 0, chipWidth - 32, chipHeight), 40);
        label.AddThemeConstantOverride("outline_size", 10);
        label.AddThemeConstantOverride("shadow_outline_size", 10);
        label.Ready += () => Look.Fit(label, 40);
        chip.AddChild(label);
        alcove.AddChild(chip);
        return alcove;
    }

    private void AddAbility(string name, string icon, string limit, string descriptionKey)
    {
        AddText(name, ThemeVariations.AccentLabel, 58, Gold, HorizontalAlignment.Left);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 16);
        var picture = Look.Picture(Look.Ui(icon), default);
        picture.CustomMinimumSize = new Vector2(48, 48);
        row.AddChild(picture);
        var text = Look.Plain(limit, ThemeVariations.NoteLabel, default, 44);
        text.AddThemeColorOverride("font_color", Fact);
        row.AddChild(text);
        _rows.AddChild(row);
        // The first line says what the ability does. The exact rules are in the loadout. Bold words need no marks here.
        AddText(_texts.Translate(descriptionKey).Split('\n')[0].Replace("**", ""), "", 46, null, HorizontalAlignment.Left);
    }

    private string Limit(string usesKey, bool isPassive, int? uses, int? cooldown)
    {
        if (isPassive) return _texts.Translate("shop.tag.passive");
        var parts = new List<string>();
        if (uses is { } count) parts.Add(_texts.Translate(usesKey, count));
        if (cooldown is { } turns) parts.Add(_texts.Translate("shop.tag.cooldown", turns));
        return parts.Count > 0 ? string.Join(", ", parts) : _texts.Translate("shop.tag.unlimited");
    }

    /// <param name="price"><c>null</c> when the thing is not for sale.</param>
    private void AddPayment(bool isOwned, Price? price, Func<Currency, Task<(Bought? Bought, Error? Error)>> buy, bool onlyRunes = false)
    {
        _note = AddText(isOwned ? "shop.buy.owned" : price is null ? "shop.soon" : "shop.buy.choose",
            isOwned ? ThemeVariations.SuccessLabel : ThemeVariations.NoteLabel, 44, isOwned ? null : Fact, HorizontalAlignment.Center);
        _note.Name = "Note";
        if (isOwned || price is null) return;

        var missingCrowns = _state.Missing(Currency.Crowns, price.Crowns);
        var missingRunes = _state.Missing(Currency.Runes, price.Runes);
        if (onlyRunes) _note.Visible = missingRunes > 0;
        if (missingRunes > 0 && (onlyRunes || missingCrowns > 0) || missingCrowns > 0)
        {
            _note.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
            ShowProblem(onlyRunes ? _texts.Translate("shop.buy.missing_runes", Look.Number(missingRunes))
                : missingRunes > 0 ? _texts.Translate("shop.buy.missing_both", Look.Number(missingCrowns), Look.Number(missingRunes))
                : _texts.Translate("shop.buy.missing_crowns", Look.Number(missingCrowns)));
        }

        var row = new HBoxContainer { Name = "Prices", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 24);
        foreach (var currency in onlyRunes ? new[] { Currency.Runes } : [Currency.Crowns, Currency.Runes])
        {
            var amount = ShopState.Amount(price, currency);
            var button = PriceButton(currency, amount, _state.Missing(currency, amount) == 0);
            button.Pressed += () => _ = PayAsync(row, () => buy(currency));
            row.AddChild(button);
        }
        _rows.AddChild(Padded(row, top: 8, bottom: 8));
    }

    private Button PriceButton(Currency currency, int amount, bool canPay)
    {
        var button = new Button
        {
            Name = currency.ToString(), ThemeTypeVariation = ThemeVariations.PrimaryButton, Disabled = !canPay,
            CustomMinimumSize = new Vector2((Inner - 24) / 2, PriceHeight),
        };
        button.AddChild(Look.Picture(Look.Icon(currency), new Rect2(88, 40, 72, 72)));
        var number = Look.Plain(Look.Number(amount), canPay ? ThemeVariations.SubheadingLabel : ThemeVariations.ErrorLabel, new Rect2(176, 0, 230, 152), 68);
        number.Ready += () => number.AddThemeFontOverride("font", number.GetThemeFont("font", ThemeVariations.PriceLabel));
        button.AddChild(number);
        _addClick(button);
        return button;
    }

    private async Task PayAsync(Control buttons, Func<Task<(Bought? Bought, Error? Error)>> buy)
    {
        // Until the answer nothing can be pressed twice.
        var enabled = buttons.GetChildren().OfType<Button>().Where(button => !button.Disabled).ToList();
        foreach (var button in enabled) button.Disabled = true;
        var (bought, error) = await buy();
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        if (bought is not null)
        {
            Visible = false;
            Finished?.Invoke(bought);
            return;
        }
        if (!IsInstanceValid(buttons) || error is null) return;

        _note.AutoTranslateMode = AutoTranslateModeEnum.Inherit;
        ShowProblem("error." + error.Code);
        // The price on the buttons is still the right one only when the shop did not say otherwise.
        if (error.Code is ErrorCode.NoConnection or ErrorCode.ServerUnavailable or ErrorCode.Unknown)
            foreach (var button in enabled) button.Disabled = false;
    }

    private void ShowProblem(string text)
    {
        _note.Visible = true;
        _note.Text = text;
        _note.ThemeTypeVariation = ThemeVariations.ErrorLabel;
        _note.RemoveThemeColorOverride("font_color");
    }

    private Label AddText(string text, string variation, int size, Color? color, HorizontalAlignment align)
    {
        var label = Look.Line(text, variation, default, size, align);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(Inner, 0);
        if (color is { } own) label.AddThemeColorOverride("font_color", own);
        _rows.AddChild(label);
        return label;
    }

    private static MarginContainer Padded(Control content, int top = 0, int bottom = 0)
    {
        var margin = new MarginContainer { Name = content.Name + "Place", MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_top", top);
        margin.AddThemeConstantOverride("margin_bottom", bottom);
        margin.AddChild(content);
        return margin;
    }
}

/// <summary>A niche with cut corners that shows the background of the menu and a figure in front of it.</summary>
internal sealed partial class Alcove : Control
{
    private const float Cut = 46;
    private static readonly Color Outline = new("1b1133");
    private readonly Texture2D _figure = null!;
    private readonly Texture2D _view = null!;

    public Alcove()
    {
    }

    public Alcove(Texture2D figure)
    {
        (_figure, _view) = (figure, Look.Ui(UiNames.BackgroundMenu));
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Draw()
    {
        var shape = Shapes.CutCorners(Size, Cut);
        // The part with the sun, at the scale of the menu.
        var corner = new Vector2(108, 700);
        Vector2[] texturePoints = [.. shape.Select(point => (corner + point) / _view.GetSize())];
        DrawColoredPolygon(shape, Colors.White, texturePoints, _view);
        // The figure is drawn for the window of a card. Its body goes down to the lower edge, away from the cut corners.
        var height = Size.Y * 0.98f;
        var width = height * _figure.GetWidth() / _figure.GetHeight();
        DrawTextureRect(_figure, new Rect2((Size.X - width) / 2, Size.Y - height, width, height), tile: false);
        DrawPolyline([.. shape, shape[0], shape[1]], Outline, 8);
    }
}

/// <summary>A small plate in any color, e.g. of a set.</summary>
internal sealed partial class ColorPlate : Control
{
    private readonly Color _color;

    public ColorPlate()
    {
    }

    public ColorPlate(Color color)
    {
        _color = color;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var shape = Shapes.CutCorners(Size, 18);
        DrawColoredPolygon(shape, _color);
        DrawPolyline([.. shape, shape[0], shape[1]], new Color("1b1133"), 8, antialiased: true);
    }
}

internal static class Shapes
{
    /// <summary>The shape of everything in the interface.</summary>
    public static Vector2[] CutCorners(Vector2 size, float cut) =>
    [
        new(cut, 0), new(size.X - cut, 0), new(size.X, cut), new(size.X, size.Y - cut),
        new(size.X - cut, size.Y), new(cut, size.Y), new(0, size.Y - cut), new(0, cut),
    ];
}
