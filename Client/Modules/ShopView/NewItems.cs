using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.ShopView;

/// <summary>Shows what the player has just bought, over the whole screen.</summary>
internal sealed partial class NewItems : CanvasLayer
{
    private const float RaysSize = 1800;
    private const float AppearSeconds = 0.35f;

    private readonly Control _shade = new ColorRect { Name = "Shade", Color = new Color(0.063f, 0.031f, 0.125f, 0.86f) };
    private readonly TextureRect _rays = Look.Picture(null, new Rect2(0, 0, RaysSize, RaysSize));
    private readonly VBoxContainer _rows = new() { Name = "Rows", MouseFilter = Control.MouseFilterEnum.Ignore };
    private ShopState _state = null!;
    private ILocalizer _texts = null!;
    private Action<BaseButton> _addClick = null!;

    public event Action? LoadoutPressed;

    public void Setup(ShopState state, ILocalizer texts, Action<BaseButton> addClick) => (_state, _texts, _addClick) = (state, texts, addClick);

    public override void _Ready()
    {
        Layer = 11;
        Visible = false;
        _rays.Texture = Look.Ui(UiNames.Rays);
        AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _shade.AddChild(_rays);
        _rows.AddThemeConstantOverride("separation", 32);
        _shade.AddChild(_rows);
        _shade.Resized += Arrange;
        _rows.MinimumSizeChanged += Arrange;
    }

    public override void _Input(InputEvent input)
    {
        if (Visible && input is (InputEventScreenDrag or InputEventMouseMotion { ButtonMask: MouseButtonMask.Left }))
            GetViewport().SetInputAsHandled();
    }

    public void Close() => Visible = false;

    public void Open(Bought bought)
    {
        Look.Clear(_rows);
        var title = Look.Line(bought.Commander is not null ? "shop.new.commander" : bought.Pawns.Count > 1 ? "shop.new.pawns" : "shop.new.pawn",
            ThemeVariations.TitleLabel, new Rect2(0, 0, ShopPage.ColumnWidth, 140), 124);
        title.CustomMinimumSize = title.Size;
        title.AddThemeColorOverride("font_color", new Color("ffc85c"));
        _rows.AddChild(title);
        Look.Fit(title, 124);
        _rows.AddChild(Cards(bought));

        if (bought.Pawns.Count > 0 && _state.ShelfOf(bought.Pawns[0].Id) is { } shelf)
            _rows.AddChild(Plates.Ribbon(shelf.Set.NameKey, new Color(shelf.Set.Color), $"{shelf.Owned}/{PawnSetDefinition.Size}", 856));
        if (bought.CompletedSetRunes > 0) _rows.AddChild(Bonus(bought.CompletedSetRunes));

        AddButton("ToLoadout", "shop.new.to_loadout", ThemeVariations.PrimaryButton, new Vector2(680, 170), 76, () => LoadoutPressed?.Invoke());
        AddButton("Back", "shop.new.back", "", new Vector2(480, 144), 60, null);

        Visible = true;
        Arrange();
        _shade.Modulate = Colors.Transparent;
        CreateTween().TweenProperty(_shade, "modulate", Colors.White, AppearSeconds);
    }

    /// <summary>One large card, or up to four in rows of two.</summary>
    private static VBoxContainer Rows(IReadOnlyList<CharacterCard> cards, float width)
    {
        var rows = new VBoxContainer { Name = "Cards", MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 24);
        foreach (var pair in cards.Chunk(2))
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 24);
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
        row.AddThemeConstantOverride("separation", 16);
        row.AddChild(Look.Plain(_texts.Translate("shop.new.bonus", Look.Number(runes)), ThemeVariations.SuccessLabel, default, 54));
        var icon = Look.Picture(Look.Icon(Currency.Runes), default);
        icon.CustomMinimumSize = new Vector2(64, 64);
        row.AddChild(icon);
        return row;
    }

    private void AddButton(string name, string text, string variation, Vector2 size, int font, Action? action)
    {
        var button = new Button { Name = name, Text = text, ThemeTypeVariation = variation, CustomMinimumSize = size, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        button.AddThemeFontSizeOverride("font_size", font);
        button.Pressed += () =>
        {
            Close();
            action?.Invoke();
        };
        _addClick(button);
        _rows.AddChild(button);
    }

    private void Arrange()
    {
        if (!Visible) return;
        var needed = _rows.GetCombinedMinimumSize();
        // On a low screen the whole page gets smaller. The room above and below is for the camera and the system bar.
        var scale = Math.Min(1, (_shade.Size.Y - 200) / needed.Y);
        _rows.Size = needed;
        _rows.Scale = Vector2.One * scale;
        _rows.Position = (_shade.Size - needed * scale) / 2;
        _rays.Position = (_shade.Size - _rays.Size) / 2 - new Vector2(0, 160);
    }
}
