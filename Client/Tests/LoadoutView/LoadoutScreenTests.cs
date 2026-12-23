using Godot;
using Runepawn.Client.LoadoutView;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.Tests.LoadoutView;

internal sealed partial class LoadoutScreenTests : EngineTestCase
{
    private readonly FakeLoadoutClient _client = new();
    private readonly FakeNavigator _navigator = new(ScreenId.Loadout);
    private LoadoutScreen _screen = null!;

    [EngineTest]
    public async Task Shows_the_loadout_and_the_collection()
    {
        await OpenAsync();

        Equal(4, Cards("%Slots").Count);
        Equal(6, Cards("%PawnGrid").Count);
        Equal(1, Cards("%CommanderGrid").Count);
        Check(HasText(Cards("%Slots")[0], "pawn.wolf.name"), "The first slot must hold the Wolf.");
        Check(HasText(Cards("%PawnGrid")[4], "loadout.kind.active"), "A free pawn shows its ability type.");
    }

    [EngineTest]
    public async Task Every_card_has_a_picture()
    {
        await OpenAsync();

        foreach (var card in Cards("%PawnGrid").Concat(Cards("%Slots")).Concat(Cards("%CommanderGrid")))
            Check(card.FindChildren("*", "TextureRect", owned: false).Cast<TextureRect>().Single().Texture is not null, "A model is missing.");
    }

    [EngineTest]
    public async Task Filter_leaves_one_ability_type()
    {
        await OpenAsync();

        Press(_screen.GetNode("%Filters").GetChild<Button>(3));

        Equal(1, Cards("%PawnGrid").Count);
        Check(HasText(Cards("%PawnGrid")[0], "pawn.wizard.name"), "Only the Wizard takes a turn.");
    }

    [EngineTest]
    public async Task Pawn_is_swapped_in_by_pointing_at_a_slot()
    {
        await OpenAsync();

        Press(Cards("%PawnGrid")[5]);
        Check(_screen.GetNode<Control>("Details").Visible, "A card opens its details.");
        Press(_screen.GetNode<Button>("%Action"));
        Check(_screen.GetNode<Control>("%CancelSwap").Visible, "A full loadout asks for the slot.");
        Press(Cards("%Slots")[1]);

        Equal(PawnTypes.Assassin, _client.Stored.Pawns[1]);
        Check(!_screen.GetNode<Control>("%CancelSwap").Visible, "The swap is over.");
    }

    [EngineTest]
    public async Task Incomplete_loadout_is_not_saved_until_it_is_filled()
    {
        await OpenAsync();

        Press(Cards("%Slots")[0]);
        Press(_screen.GetNode<Button>("%Action"));
        Equal(0, _client.SaveRequests.Count);
        Equal("ErrorLabel", _screen.GetNode<Label>("%Status").ThemeTypeVariation.ToString());

        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        Equal(1, _client.SaveRequests.Count);
        Equal(PawnTypes.Trapper, _client.Stored.Pawns[0]);
    }

    [EngineTest]
    public async Task Failed_load_can_be_repeated()
    {
        _client.Failure = ErrorCode.NoConnection;
        await OpenAsync();
        Equal("error.NoConnection", _screen.GetNode<Label>("%MessageText").Text);

        _client.Failure = null;
        Press(_screen.GetNode<Button>("%RetryLoad"));

        Check(_screen.GetNode<Control>("%Content").Visible, "The loadout must appear after the retry.");
    }

    [EngineTest]
    public async Task Closing_during_a_save_is_safe()
    {
        await OpenAsync();
        var gate = new TaskCompletionSource();
        _client.SaveGate = gate.Task;
        Press(Cards("%PawnGrid")[4]);
        Press(_screen.GetNode<Button>("%Action"));
        Press(Cards("%Slots")[3]);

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
    public async Task Every_button_and_card_clicks()
    {
        await OpenAsync();
        var click = _screen.GetNode<AudioStreamPlayer>("Click");

        // Runs again after a change, because the cards are then new.
        for (var slot = 0; slot < 2; slot++)
        {
            foreach (var button in _screen.FindChildren("*", nameof(BaseButton), owned: false).Cast<BaseButton>())
            {
                click.Stop();
                button.EmitSignal(BaseButton.SignalName.ButtonDown);
                Check(click.Playing, $"The button {button.Name} is silent.");
            }
            Press(Cards("%Slots")[slot]);
            Press(_screen.GetNode<Button>("%Action"));
        }
    }

    /// <summary>16:9 and 20:9, as a whole screen and as a tab between the menu's bars.</summary>
    [EngineTest]
    public async Task Layout_fits_every_screen_and_language()
    {
        foreach (var size in new Vector2I[] { new(1080, 1920), new(1080, 2400), new(1080, 1570), new(1080, 2050) })
            foreach (var locale in new[] { "pl", "en" })
            {
                TranslationServer.SetLocale(locale);
                await OpenAsync(size);
                CheckFits(size, locale);

                Press(Cards("%PawnGrid")[4]);
                await NextFrameAsync();
                CheckFits(size, locale);

                Press(_screen.GetNode<Button>("%Action"));
                await NextFrameAsync();
                CheckFits(size, locale);
                _screen.GetParent().Free();
            }
    }

    private void CheckFits(Vector2I size, string locale)
    {
        var where = $"{size.X}x{size.Y} {locale}";
        Check(_screen.Size == size, $"{where}: the screen grew to {_screen.Size}.");
        var list = _screen.GetNode<Control>("%Collection");
        Check(list.Size.Y >= 420, $"{where}: only {list.Size.Y} px are left for the collection.");

        foreach (var control in _screen.FindChildren("*", "Control", owned: false).Cast<Control>().Where(c => c.IsVisibleInTree()))
        {
            var rect = control.GetGlobalRect();
            Check(rect.Position.X >= -1 && rect.End.X <= size.X + 1, $"{where}: {control.Name} sticks out sideways: {rect}.");
            Check(list.IsAncestorOf(control) || (rect.Position.Y >= -1 && rect.End.Y <= size.Y + 1),
                $"{where}: {control.Name} sticks out vertically: {rect}.");
            if (control is Label { ClipText: true } label)
            {
                var width = label.GetThemeFont("font").GetStringSize(label.Tr(label.Text), fontSize: label.GetThemeFontSize("font_size")).X;
                Check(width <= label.Size.X + 1, $"{where}: the text {label.Text} is cut off.");
            }
        }
    }

    private async Task OpenAsync(Vector2I? size = null)
    {
        FakeServices.LoadTexts();
        var window = new SubViewport { Size = size ?? new Vector2I(1080, 1920) };
        AddChild(window);
        _screen = GD.Load<PackedScene>("res://Modules/LoadoutView/LoadoutScreen.tscn").Instantiate<LoadoutScreen>();
        _screen.Initialize(FakeServices.Create(_client, _navigator));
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
