using Godot;
using Runepawn.Client.LoadoutView;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>
/// The screen on fake data, without a server: <c>godot --path Client res://Tests/LoadoutView/preview.tscn</c>.
/// <c>-- shots=/folder</c> saves pictures of the main states and quits. <c>locale=en</c> changes the language.
/// </summary>
internal sealed partial class Preview : Control
{
    private LoadoutScreen _screen = null!;

    public override void _Ready()
    {
        FakeServices.LoadTexts();
        TranslationServer.SetLocale(Argument("locale") ?? "pl");
        _screen = GD.Load<PackedScene>("res://Modules/LoadoutView/LoadoutScreen.tscn").Instantiate<LoadoutScreen>();
        _screen.Initialize(FakeServices.Create(new FakeLoadoutClient(), new FakeNavigator(ScreenId.Loadout)));
        AddChild(_screen);
        if (Argument("shots") is { } folder) _ = SaveShotsAsync(folder);
    }

    private async Task SaveShotsAsync(string folder)
    {
        await SaveAsync("1-loadout");
        _screen.GetNode<ScrollContainer>("%Collection").ScrollVertical = 10000;
        await SaveAsync("2-collection");
        Press(_screen.GetNode("%PawnGrid").GetChild(4));
        await SaveAsync("3-details");
        Press(_screen.GetNode("%Action"));
        await SaveAsync("4-swap");
        Press(_screen.GetNode("%CancelSwap"));
        Press(_screen.GetNode("%Slots").GetChild(0));
        Press(_screen.GetNode("%Action"));
        await SaveAsync("5-incomplete");
        GetTree().Quit();

        async Task SaveAsync(string name)
        {
            for (var i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        }
    }

    private static void Press(Node button) => button.EmitSignal(BaseButton.SignalName.Pressed);

    private static string? Argument(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
}
