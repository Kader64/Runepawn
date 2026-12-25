using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.ShopView;

/// <summary>Shows what the player has just bought, over the whole screen.</summary>
internal sealed partial class NewItems : WindowLayer
{
    private const float RaysSize = 1800;
    private const float AppearSeconds = 0.35f;
    /// <summary>Of a whole turn of the rays. Slow, so that the card stays the most important.</summary>
    private const float TurnSeconds = 24;

    private readonly TextureRect _rays = Look.Picture(null, new Rect2(0, 0, RaysSize, RaysSize));
    private readonly VBoxContainer _rows = new() { Name = "Rows", MouseFilter = Control.MouseFilterEnum.Ignore };
    private ShopState _state = null!;
    private ILocalizer _texts = null!;

    public event Action? LoadoutPressed;

    public void Setup(ShopState state, ILocalizer texts) => (_state, _texts) = (state, texts);

    public override void _Ready()
    {
        base._Ready();
        Layer = 11;
        // The game behind it does not matter now.
        Shade.Color = UiColors.Shade with { A = 0.86f };
        _rays.Texture = Look.Ui(UiNames.Rays);
        _rays.PivotOffset = _rays.Size / 2;
        Shade.AddChild(_rays);
        _rows.AddThemeConstantOverride("separation", Spacing.Parts);
        Shade.AddChild(_rows);
        Shade.Resized += Arrange;
        _rows.MinimumSizeChanged += Arrange;
    }

    public void Open(Bought bought)
    {
        Look.Clear(_rows);
        var title = Look.Line(bought.Commander is not null ? "shop.new.commander" : bought.Pawns.Count > 1 ? "shop.new.pawns" : "shop.new.pawn",
            ThemeVariations.TitleLabel, new Rect2(0, 0, Spacing.ScreenContent, 140));
        title.CustomMinimumSize = title.Size;
        title.AddThemeColorOverride("font_color", UiColors.Amber);
        _rows.AddChild(title);
        Look.Fit(title, TextSize.Title);
        _rows.AddChild(Cards(bought));

        if (bought.Pawns.Count > 0 && _state.ShelfOf(bought.Pawns[0].Id) is { } shelf)
            _rows.AddChild(Plates.Ribbon(shelf.Set.NameKey, new Color(shelf.Set.Color), $"{shelf.Owned}/{PawnSetDefinition.Size}", 856));
        if (bought.CompletedSetRunes > 0) _rows.AddChild(Bonus(bought.CompletedSetRunes));

        WindowButtons.AddMain(_rows, "ToLoadout", "shop.new.to_loadout", () =>
        {
            Close();
            LoadoutPressed?.Invoke();
        });
        WindowButtons.AddSecond(_rows, "Back", "shop.new.back", Close);

        Visible = true;
        Arrange();
        Shade.Modulate = Colors.Transparent;
        CreateTween().TweenProperty(Shade, "modulate", Colors.White, AppearSeconds);
    }

    /// <summary>The light comes from the middle of the cards and turns slowly for as long as the page is open.</summary>
    public override void _Process(double delta)
    {
        if (!Visible) return;
        _rays.Rotation = Mathf.PosMod(_rays.Rotation + Mathf.Tau / TurnSeconds * (float)delta, Mathf.Tau);
        _rays.Position = _rows.GetNode<Control>("Cards").GetGlobalRect().GetCenter() - _rays.Size / 2;
    }

    /// <summary>One large card, or up to four in rows of two.</summary>
    private static VBoxContainer Rows(IReadOnlyList<CharacterCard> cards, float width)
    {
        var rows = new VBoxContainer { Name = "Cards", MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", Spacing.Parts);
        foreach (var pair in cards.Chunk(2))
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", Spacing.Parts);
            foreach (var card in pair)
            {
                var place = new Control { CustomMinimumSize = new Vector2(width, CharacterCard.HeightFor(width)), MouseFilter = Control.MouseFilterEnum.Ignore };
                place.AddChild(card);
                row.AddChild(place);
            }
            rows.AddChild(row);
        }
        return rows;
    }

    private VBoxContainer Cards(Bought bought)
    {
        var width = bought.Pawns.Count switch { <= 1 => 520f, 2 => 440f, _ => 288f };
        return Rows(bought.Commander is { } commander
            ? [CharacterCard.ForCommander(commander, width)]
            : [.. bought.Pawns.Select(pawn => CharacterCard.ForPawn(pawn, _state.ShelfOf(pawn.Id)?.Set.Id, width))], width);
    }

    private HBoxContainer Bonus(int runes)
    {
        var row = new HBoxContainer { Name = "Bonus", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Label);
        row.AddChild(Look.Plain(_texts.Translate("shop.new.bonus", Look.Number(runes)), ThemeVariations.SuccessLabel, default, TextSize.Subheading));
        var icon = Look.Picture(Look.Icon(Currency.Runes), default);
        icon.CustomMinimumSize = new Vector2(64, 64);
        row.AddChild(icon);
        return row;
    }

    private void Arrange()
    {
        if (!Visible) return;
        var needed = _rows.GetCombinedMinimumSize();
        // On a low screen the whole page gets smaller. The room above and below is for the camera and the system bar.
        var scale = Math.Min(1, (Shade.Size.Y - 200) / needed.Y);
        _rows.Size = needed;
        _rows.Scale = Vector2.One * scale;
        _rows.Position = (Shade.Size - needed * scale) / 2;
    }
}
