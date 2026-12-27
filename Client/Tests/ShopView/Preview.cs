using Godot;
using Runepawn.Client.App;
using Runepawn.Client.ShopView;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.ShopView;

/// <summary>
/// The shop on fake data, without a server: <c>godot --path Client res://Tests/ShopView/preview.tscn</c>.
/// <c>-- locale=pl</c> changes the language, and <c>-- shots=/folder</c> saves pictures of the main states and quits.
/// </summary>
internal sealed partial class Preview : Control
{
    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));
    private ShopScreen _screen = null!;

    public override void _Ready()
    {
        TranslationServer.SetLocale(Argument("locale") ?? "en");
        _screen = ShopHarness.Create(new FakeShop(), _events);
        _events.Subscribe<TabRequested>(e => GD.Print($"The shop asks for the tab {e.Tab}."));
        AddChild(_screen);
        _screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // The places of the camera and of the tab bar.
        (_screen.OffsetTop, _screen.OffsetBottom) = (80, -250);
        foreach (var window in _screen.GetChildren().OfType<OfferWindow>()) window.SafeArea = view => view.GetVisibleRect().GrowIndividual(0, -80, 0, 0);
        if (Argument("shots") is { } folder) _ = SaveShotsAsync(folder);
    }

    public override void _Process(double delta) => _events.Pump();

    private async Task SaveShotsAsync(string folder)
    {
        var list = _screen.GetNode<ScrollContainer>("%List");
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        await SaveAsync("1-top");
        for (var i = 2; i <= 4; i++)
        {
            list.ScrollVertical = (i - 1) * 1500;
            await SaveAsync($"{i}-list");
        }
        list.ScrollVertical = 0;
        Press("Pawn_famine");
        await SaveAsync("5-too-poor");
        Press("Details", "Character");
        await SaveAsync("5-details");
        _screen.HandleBackButton();
        Press("Pawn_alchemist");
        await SaveAsync("6-buy");
        Press("Crowns", "Character");
        await SaveAsync("7-new-pawn");
        _screen.HandleBackButton();
        Press("Bundle");
        await SaveAsync("8-set");
        Press("Runes", "Set");
        await SaveAsync("9-new-set");
        _screen.HandleBackButton();
        Press("Commander_herald");
        await SaveAsync("10-commander");
        _screen.HandleBackButton();
        Press("Gift");
        await SaveAsync("11-gift");
        GetTree().Quit();

        void Press(string name, string inside = "") =>
            (inside == "" ? _screen : _screen.GetNode(inside)).FindChildren(name, "Button", owned: false)[0].EmitSignal(BaseButton.SignalName.Pressed);

        async Task SaveAsync(string name)
        {
            await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        }
    }

    private static string? Argument(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
}
