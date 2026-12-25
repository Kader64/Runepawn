using Godot;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Ui;

/// <summary>What <see cref="NewItems"/> shows.</summary>
/// <param name="Set">Of the pawns.</param>
/// <param name="OwnedInSet">How many pawns of the set the player has now.</param>
/// <param name="CompletedSetRunes">Runes for a set that this purchase completed, otherwise 0.</param>
internal sealed record NewCharacters(
    IReadOnlyList<PawnDefinition> Pawns, CommanderDefinition? Commander = null, PawnSetDefinition? Set = null, int OwnedInSet = 0, int CompletedSetRunes = 0);

/// <summary>Shows what the player has just bought, over the whole screen. The same after every purchase, wherever it was made.</summary>
internal sealed partial class NewItems : WindowLayer
{
    private const float RaysSize = 1800;
    private const float AppearSeconds = 0.35f;

    private readonly Rays _rays = new();
    private readonly VBoxContainer _rows = new() { Name = "Rows", MouseFilter = Control.MouseFilterEnum.Ignore };
    private ILocalizer _texts = null!;
    private Action? _onClosed;

    public void Setup(ILocalizer texts) => _texts = texts;

    public override void _Ready()
    {
        base._Ready();
        Layer = 11;
        // The game behind it does not matter now.
        Shade.Color = UiColors.Shade with { A = 0.86f };
        Shade.AddChild(_rays);
        _rows.AddThemeConstantOverride("separation", Spacing.Parts);
        Shade.AddChild(_rows);
        Shade.Resized += Arrange;
        _rows.MinimumSizeChanged += Arrange;
    }

    /// <param name="action">What else the player can do now, above the button that goes back.</param>
    /// <param name="onClosed">Runs however the page is closed, before the action.</param>
    public void Open(NewCharacters bought, CharacterAction? action = null, Action? onClosed = null)
    {
        _onClosed = onClosed;
        Look.Clear(_rows);
        var title = Look.Line(bought.Commander is not null ? "ui.new.commander" : bought.Pawns.Count > 1 ? "ui.new.pawns" : "ui.new.pawn",
            ThemeVariations.TitleLabel, new Rect2(0, 0, Spacing.ScreenContent, 140));
        title.CustomMinimumSize = title.Size;
        title.AddThemeColorOverride("font_color", UiColors.Amber);
        _rows.AddChild(title);
        Look.Fit(title, TextSize.Title);
        _rows.AddChild(Cards(bought));

        if (bought.Set is { } set)
            _rows.AddChild(Plates.Ribbon(set.NameKey, new Color(set.Color), $"{bought.OwnedInSet}/{PawnSetDefinition.Size}", 856));
        if (bought.CompletedSetRunes > 0) _rows.AddChild(Bonus(bought.CompletedSetRunes));

        if (action is not null)
            WindowButtons.AddMain(_rows, "Action", action.TextKey, () =>
            {
                Close();
                action.Run();
            });
        WindowButtons.AddSecond(_rows, "Back", "ui.new.back", Close);

        Visible = true;
        Arrange();
        Shade.Modulate = Colors.Transparent;
        CreateTween().TweenProperty(Shade, "modulate", Colors.White, AppearSeconds);
    }

    public override void Close()
    {
        base.Close();
        var onClosed = _onClosed;
        _onClosed = null;
        onClosed?.Invoke();
    }

    /// <summary>The light comes from the middle of the cards, also after the rows find their places.</summary>
    public override void _Process(double delta)
    {
        if (Visible) _rays.Place(_rows.GetNode<Control>("Cards").GetGlobalRect().GetCenter(), RaysSize);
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

    private static VBoxContainer Cards(NewCharacters bought)
    {
        var width = bought.Pawns.Count switch { <= 1 => 520f, 2 => 440f, _ => 288f };
        return Rows(bought.Commander is { } commander
            ? [CharacterCard.ForCommander(commander, width)]
            : [.. bought.Pawns.Select(pawn => CharacterCard.ForPawn(pawn, bought.Set?.Id, width))], width);
    }

    private HBoxContainer Bonus(int runes)
    {
        var row = new HBoxContainer { Name = "Bonus", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", Spacing.Label);
        row.AddChild(Look.Plain(_texts.Translate("ui.new.bonus", Look.Number(runes)), ThemeVariations.SuccessLabel, default, TextSize.Subheading));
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
