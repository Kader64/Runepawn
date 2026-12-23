using Godot;
using Runepawn.Contracts.Assets;

namespace Runepawn.Client.Menu;

/// <summary>The list of game modes.</summary>
internal sealed partial class ModeWindow : MenuWindow
{
    private const float ChooseScale = 0.8f;

    private readonly List<(ModeOption Option, ChoiceCard Card)> _cards = [];
    private ModeOption _marked = ModeOption.All[0];

    public event Action<ModeOption>? Chosen;

    protected override string TitleKey => "menu.mode.title";

    protected override void Fill(VBoxContainer rows)
    {
        var group = new ButtonGroup();
        foreach (var option in ModeOption.All)
        {
            var card = new ChoiceCard
            {
                Name = option.NameKey.Split('.')[^1],
                CustomMinimumSize = new Vector2(0, 172),
                ToggleMode = true,
                ButtonGroup = group,
                Disabled = option.Mode is null,
            };
            rows.AddChild(card);
            card.ShowMode(option);
            if (option.Mode is null) card.Modulate = new Color(1, 1, 1, 0.55f);
            card.Pressed += () => Mark(option);
            _cards.Add((option, card));
        }

        // The frame of the large button needs more height than this button has, so the whole button is made smaller.
        var place = new Control { CustomMinimumSize = new Vector2(520, 176), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        rows.AddChild(place);
        var choose = new Button
        {
            Name = "ChooseMode",
            Text = "menu.mode.choose",
            ThemeTypeVariation = ThemeVariations.PrimaryLargeButton,
            Position = new Vector2(0, 8),
            Size = new Vector2(520, 160) / ChooseScale,
            Scale = Vector2.One * ChooseScale,
        };
        choose.AddThemeFontSizeOverride("font_size", 95);
        place.AddChild(choose);
        choose.Pressed += () =>
        {
            Close();
            Chosen?.Invoke(_marked);
        };
    }

    public void Open(ModeOption current)
    {
        Mark(current);
        Open();
    }

    private void Mark(ModeOption marked)
    {
        _marked = marked;
        foreach (var (option, card) in _cards)
        {
            card.SetPressedNoSignal(option == marked);
            card.ShowMark(option == marked ? UiNames.IconCheck : null);
        }
    }
}
