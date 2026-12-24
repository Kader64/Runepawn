using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Error = Runepawn.Contracts.Common.Error;

namespace Runepawn.Client.Ui;

/// <summary>What <see cref="OfferWindow"/> sells.</summary>
/// <param name="Currencies">The player pays with one of them.</param>
/// <param name="Buy">Sends the purchase. The window waits for the answer and stays open after an error.</param>
internal sealed record Payment(Price Price, Wallet Wallet, IReadOnlyList<Currency> Currencies, Func<Currency, Task<Error?>> Buy)
{
    public static readonly IReadOnlyList<Currency> Both = [Currency.Crowns, Currency.Runes];

    public int Amount(Currency currency) => currency == Currency.Crowns ? Price.Crowns : Price.Runes;

    /// <summary>How much more the player needs, 0 when they can pay.</summary>
    public int Missing(Currency currency) => Math.Max(0, Amount(currency) - (currency == Currency.Crowns ? Wallet.Crowns : Wallet.Runes));
}

/// <summary>
/// A window that can take a payment. While something is for sale, the balances stand above the window. The buttons with prices are the
/// confirmation, so nothing is bought with a single touch in a list. A price that is too high shakes and points at the balance.
/// </summary>
internal abstract partial class OfferWindow : SheetWindow
{
    protected const float ButtonHeight = Spacing.WindowButton, Gap = Spacing.Parts;
    /// <summary>Of a price. Two of them fill the window.</summary>
    protected static readonly Vector2 PriceSize = new((Inner - Gap) / 2, ButtonHeight);
    protected static readonly Color Fact = new("e4d9f7");
    private const float BalanceTop = 24;

    private readonly Control _balances = new() { Name = "Balances", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Dictionary<Currency, BalancePlate> _plates = new()
    {
        // The same places as in the bar of the shop, which is right behind.
        [Currency.Crowns] = new BalancePlate(Currency.Crowns, new Vector2(352, 0)),
        [Currency.Runes] = new BalancePlate(Currency.Runes, new Vector2(704, 0)),
    };
    private Label _note = null!;
    private bool _isBusy;

    protected ILocalizer Texts { get; private set; } = null!;
    /// <summary>Called for every new button, so that the screen can add its sound.</summary>
    protected Action<BaseButton> OnButton { get; private set; } = _ => { };

    protected override float SpaceAbove => _balances.Visible ? BalanceTop + BalancePlate.PlateSize.Y + 40 : base.SpaceAbove;

    public void Setup(ILocalizer texts, Action<BaseButton> onButton) => (Texts, OnButton) = (texts, onButton);

    public override void _Ready()
    {
        base._Ready();
        AddChild(_balances);
        foreach (var plate in _plates.Values) _balances.AddChild(plate);
        OnButton(GetNode<BaseButton>("Close"));
    }

    /// <summary>Stays open until the answer to a purchase, so that the player sees it.</summary>
    public override void Close()
    {
        if (!_isBusy) base.Close();
    }

    protected override void Fit()
    {
        base.Fit();
        if (!Visible) return;
        var safe = SafeArea(GetViewport());
        _balances.Position = new Vector2(safe.Position.X + (safe.Size.X - Spacing.ScreenContent) / 2, safe.Position.Y + BalanceTop);
    }

    /// <summary>Removes everything from the last time.</summary>
    protected void Empty()
    {
        Look.Clear(Rows);
        _balances.Visible = false;
    }

    /// <summary>A row of buttons or cards in the middle of the window.</summary>
    protected HBoxContainer AddRow(string name)
    {
        var row = new HBoxContainer { Name = name, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Parts);
        // Together with the distance of the rows it makes the one between two parts.
        var place = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        place.AddThemeConstantOverride("margin_top", Spacing.Parts - Spacing.Label);
        place.AddChild(row);
        Rows.AddChild(place);
        return row;
    }

    protected Label AddTitle(string name)
    {
        var title = Look.Line(name, ThemeVariations.HeadingLabel, new Rect2(0, 0, Inner, 104), 92);
        title.Name = "Name";
        title.CustomMinimumSize = title.Size;
        Rows.AddChild(title);
        Look.Fit(title, 92);
        return title;
    }

    /// <summary>One sentence above the buttons.</summary>
    protected void AddNote(string text, bool isGood = false)
    {
        _note = AddText(text, isGood ? ThemeVariations.SuccessLabel : ThemeVariations.NoteLabel, 44, isGood ? null : Fact);
        _note.Name = "Note";
    }

    /// <summary>The note of a payment: how to pay, or how much is missing.</summary>
    protected void AddPaymentNote(Payment payment, string? text)
    {
        AddNote(text ?? "");
        _note.Visible = text is not null;
        var (crowns, runes) = (Missing(Currency.Crowns), Missing(Currency.Runes));
        // Runes that are missing are no problem while Crowns are enough.
        if (crowns == 0 && (runes == 0 || payment.Currencies.Contains(Currency.Crowns))) return;
        ShowProblem(crowns > 0 && runes > 0 ? Texts.Translate("ui.buy.missing_both", Look.Number(crowns), Look.Number(runes))
            : crowns > 0 ? MissingText(Currency.Crowns, crowns)
            : MissingText(Currency.Runes, runes), isTranslated: true);

        int Missing(Currency currency) => payment.Currencies.Contains(currency) ? payment.Missing(currency) : 0;
    }

    private string MissingText(Currency currency, int amount) => Texts.Translate("ui.buy.missing_" + currency, Look.Number(amount));

    /// <summary>The balances above the window and a button for each currency.</summary>
    protected void AddPayment(Payment payment, Container buttons)
    {
        _balances.Visible = true;
        _plates[Currency.Crowns].Show(payment.Wallet.Crowns);
        _plates[Currency.Runes].Show(payment.Wallet.Runes);
        var prices = new List<PriceButton>();
        foreach (var currency in payment.Currencies)
        {
            var button = new PriceButton(currency, payment.Amount(currency), PriceSize) { IsBlocked = payment.Missing(currency) > 0 };
            button.Activated += () => _ = PayAsync(prices, () => payment.Buy(currency));
            button.Refused += () =>
            {
                ShowProblem(MissingText(currency, payment.Missing(currency)), isTranslated: true);
                Refusal.Point(_plates[currency]);
                Refusal.Point(_note);
            };
            OnButton(button);
            prices.Add(button);
            buttons.AddChild(button);
        }
    }

    private async Task PayAsync(List<PriceButton> buttons, Func<Task<Error?>> buy)
    {
        // Until the answer nothing can be pressed twice.
        _isBusy = true;
        foreach (var button in buttons) button.Disabled = true;
        var error = await buy();
        _isBusy = false;
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        // After a purchase the screen closes the window or fills it again.
        if (error is null || !IsInstanceValid(buttons[0])) return;

        ShowProblem("error." + error.Code);
        // The price on the buttons is still the right one only when the server did not say otherwise.
        if (error.Code is ErrorCode.NoConnection or ErrorCode.ServerUnavailable or ErrorCode.Unknown)
            foreach (var button in buttons) button.Disabled = false;
    }

    private void ShowProblem(string text, bool isTranslated = false)
    {
        _note.AutoTranslateMode = isTranslated ? AutoTranslateModeEnum.Disabled : AutoTranslateModeEnum.Inherit;
        _note.Visible = true;
        _note.Text = text;
        _note.ThemeTypeVariation = ThemeVariations.ErrorLabel;
        _note.RemoveThemeColorOverride("font_color");
    }
}

/// <summary>Buys for the price on it.</summary>
internal sealed partial class PriceButton : ActionButton
{
    private const float IconSize = 64;
    private const int NumberSize = 60;
    private readonly HBoxContainer _content = new() { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _number = null!;

    // Godot needs a constructor without parameters.
    public PriceButton()
    {
    }

    public PriceButton(Currency currency, int amount, Vector2 size)
    {
        Name = currency.ToString();
        ThemeTypeVariation = ThemeVariations.PrimaryButton;
        CustomMinimumSize = size;
        _content.AddThemeConstantOverride("separation", Spacing.Label);
        var icon = Look.Picture(Look.Icon(currency), default);
        icon.CustomMinimumSize = Vector2.One * IconSize;
        _content.AddChild(icon);
        _number = Look.Plain(Look.Number(amount), ThemeVariations.SubheadingLabel, default, NumberSize);
        _content.AddChild(_number);
        AddChild(_content);
    }

    public override void _Ready()
    {
        base._Ready();
        if (IsBlocked) _number.ThemeTypeVariation = ThemeVariations.ErrorLabel;
        _number.AddThemeFontOverride("font", _number.GetThemeFont("font", ThemeVariations.PriceLabel));
        // On the face of the button, without the thick edge below it.
        _content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _content.OffsetBottom = -12;
    }
}
