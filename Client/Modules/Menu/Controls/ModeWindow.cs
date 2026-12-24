using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Menu;

/// <summary>The list of game modes. The mode with bots also asks for their number.</summary>
internal sealed partial class ModeWindow : TitledWindow
{
    private const int CardHeight = 172, BotsHeight = 160;

    private readonly List<(ModeOption Option, ChoiceCard Card)> _cards = [];
    private readonly List<Button> _botButtons = [];
    private readonly Control _bots = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private ModeChoice _marked = ModeChoice.Default;

    public event Action<ModeChoice>? Chosen;

    protected override string TitleKey => "menu.mode.title";

    protected override void Fill()
    {
        var group = new ButtonGroup();
        foreach (var option in ModeOption.All)
        {
            var card = new ChoiceCard { Name = option.NameKey.Split('.')[^1], ToggleMode = true, ButtonGroup = group };
            Rows.AddChild(card);
            card.Show(option.Icon, option.NameKey, option.InfoKey);
            card.Pressed += () => Mark(_marked with { Option = option });
            _cards.Add((option, card));
            if (option.Mode == GameMode.BotMatch) card.AddChild(_bots);
        }

        _bots.Position = new Vector2(170, 160);
        var numbers = new ButtonGroup();
        for (var i = 0; i < JoinQueueRequest.MaxBots; i++)
        {
            var bots = i + 1;
            var button = new TouchButton
            {
                Name = $"Bots{bots}",
                Text = $"{bots}",
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = ThemeVariations.FilterButton,
                ToggleMode = true,
                ButtonGroup = numbers,
                Position = new Vector2(i * 160, 0),
                Size = new Vector2(144, 120),
            };
            button.AddThemeFontSizeOverride("font_size", TextSize.Strong);
            _bots.AddChild(button);
            button.Pressed += () => Mark(_marked with { Bots = bots });
            _botButtons.Add(button);
        }

        AddMainButton("ChooseMode", "menu.mode.choose", () =>
        {
            Close();
            Chosen?.Invoke(_marked);
        });
    }

    public void Open(ModeChoice current)
    {
        Mark(current);
        Open();
    }

    private void Mark(ModeChoice marked)
    {
        _marked = marked;
        foreach (var (option, card) in _cards)
        {
            card.SetPressedNoSignal(option == marked.Option);
            card.ShowMark(option == marked.Option ? UiNames.IconCheck : null);
            var asksForBots = option == marked.Option && option.Mode == GameMode.BotMatch;
            card.CustomMinimumSize = new Vector2(0, CardHeight + (asksForBots ? BotsHeight : 0));
        }
        _bots.Visible = marked.Option.Mode == GameMode.BotMatch;
        for (var i = 0; i < _botButtons.Count; i++) _botButtons[i].SetPressedNoSignal(i + 1 == marked.Bots);
    }
}
