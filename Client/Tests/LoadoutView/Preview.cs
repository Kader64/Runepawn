using Godot;
using Runepawn.Client.LoadoutView;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>
/// The screen on fake data, without a server: <c>godot --path Client res://Tests/LoadoutView/preview.tscn</c>.
/// <c>-- shots=/folder all=1</c> also saves every description, and <c>-- shots=/folder</c> saves pictures of the main states and quits. <c>locale=pl</c> changes the language.
/// <c>locked=1</c> takes away some pawns and a commander, which then have a price.
/// <c>insets=130,70</c> keeps the top and bottom free, like a camera hole and a gesture bar do.
/// </summary>
internal sealed partial class Preview : Control
{
    private LoadoutScreen _screen = null!;

    public override void _Ready()
    {
        FakeServices.LoadTexts();
        TranslationServer.SetLocale(Argument("locale") ?? "en");
        _screen = GD.Load<PackedScene>("res://Modules/LoadoutView/LoadoutScreen.tscn").Instantiate<LoadoutScreen>();
        var client = new FakeLoadoutClient();
        var economy = new FakeEconomyClient();
        FakeServices.AddMorePawns(client);
        FakeServices.AddSets(client);
        if (Argument("locked") is not null)
            foreach (var (pawn, price) in new[] { (PawnTypes.Trapper, 500), (PawnTypes.Siren, 1000), (PawnTypes.Inferno, 1500), (PawnTypes.Phoenix, 1500), (PawnTypes.Alchemist, 800) })
            {
                client.OwnedPawns.Remove(pawn);
                economy.Prices[pawn] = price;
            }
        client.MoreCommanders.Add(new CommanderDefinition(Commanders.Herald, "commander.herald.name", "commander.herald.description", null));
        if (Argument("locked") is null) client.OwnedCommanders.Add(Commanders.Herald);
        else economy.CommanderPrices[Commanders.Herald] = 1000;
        economy.Wallet = new Wallet(1250, 40);
        _screen.Initialize(FakeServices.Create(client, new FakeNavigator(ScreenId.Loadout), economy));
        AddChild(_screen);
        if (Argument("insets")?.Split(',').Select(int.Parse).ToArray() is [var top, var bottom])
        {
            _screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            (_screen.OffsetTop, _screen.OffsetBottom) = (top, -bottom);
            _screen.GetNode<DetailsSheet>("Details").SafeArea = view =>
                view.GetVisibleRect().GrowIndividual(0, -top, 0, -bottom);
        }
        if (Argument("shots") is { } folder) _ = SaveShotsAsync(folder);
    }

    private async Task SaveShotsAsync(string folder)
    {
        await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
        await SaveAsync("1-loadout");
        _screen.GetNode<ScrollContainer>("%Content").ScrollVertical = 10000;
        await SaveAsync("2-collection");
        Press(_screen.GetNode("%SetFilters").GetChild(1));
        _screen.GetNode<ScrollContainer>("%Content").ScrollVertical = 700;
        await SaveAsync("2-set");
        Press(_screen.GetNode("%SetFilters").GetChild(0));
        Press(_screen.GetNode("%PawnGrid").GetChild(5));
        await SaveAsync("3-details");
        Press(_screen.GetNode("%Action"));
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        await SaveAsync("4-swap");
        _screen.HandleBackButton();
        Press(_screen.GetNode("%Case/%Places").GetChild(2));
        await SaveAsync("5-chosen-details");
        Press(_screen.GetNode("%Action"));
        await SaveAsync("6-empty");
        if (Argument("all") is not null) await SaveDetailsAsync();
        GetTree().Quit();

        async Task SaveDetailsAsync()
        {
            var grid = _screen.GetNode("%PawnGrid");
            for (var i = 0; i < grid.GetChildCount(); i++)
            {
                Press(grid.GetChild(i));
                await SaveAsync($"short-{i:00}");
                Press(_screen.GetNode("%Rules"));
                await SaveAsync($"pawn-{i:00}");
                _screen.HandleBackButton();
            }
            Press(_screen.GetNode("%Case/%Lid"));
            await SaveAsync("short-commander");
            Press(_screen.GetNode("%Rules"));
            await SaveAsync("pawn-commander");
            _screen.HandleBackButton();
            Press(_screen.GetNode("%CommanderGrid").GetChild(1));
            Press(_screen.GetNode("%Rules"));
            await SaveAsync("pawn-commander-2");
        }

        async Task SaveAsync(string name)
        {
            for (var i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        }
    }

    private static void Press(Node button)
    {
        if (button is BaseButton { ToggleMode: true } toggle) toggle.ButtonPressed = true;
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static string? Argument(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
}
