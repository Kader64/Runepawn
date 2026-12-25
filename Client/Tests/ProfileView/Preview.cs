using Godot;
using Runepawn.Client.App;
using Runepawn.Client.ProfileView;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Statistics;

namespace Runepawn.Client.Tests.ProfileView;

/// <summary>
/// The profile on fake data, without a server: <c>godot --path Client res://Tests/ProfileView/preview.tscn</c>.
/// <c>-- locale=pl</c> changes the language, <c>new=1</c> shows a player without a match, <c>large=1</c> one with very large numbers, and
/// <c>shots=/folder</c> saves pictures of the main states and quits.
/// </summary>
internal sealed partial class Preview : Control
{
    private readonly ClientEventBus _events = new(e => GD.PushError(e.ToString()));
    private ProfileScreen _screen = null!;

    public override void _Ready()
    {
        var server = new FakeServer();
        if (Argument("new") is not null) (server.Statistics, server.Level) = (FakeServer.None, new(1, 0, 200));
        if (Argument("large") is not null)
        {
            var played = FakeServer.Played;
            server.Statistics = played with { Board = new BoardStatistics(999_999, 1_250_000, 12_345_678), Modes = [.. played.Modes.Select(mode => mode with { Played = 104_250, Won = 98_765 })] };
            server.Profile = server.Profile with { DisplayName = "Wojownik Mgieł" };
        }
        _screen = ProfileHarness.Create(server, _events);
        TranslationServer.SetLocale(Argument("locale") ?? "en");
        _events.Subscribe<TabRequested>(e => GD.Print($"The profile asks for the tab {e.Tab}."));
        AddChild(_screen);
        _screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // The place of the camera.
        _screen.OffsetTop = 80;
        if (Argument("shots") is { } folder) _ = SaveShotsAsync(folder);
    }

    public override void _Process(double delta) => _events.Pump();

    private async Task SaveShotsAsync(string folder)
    {
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        await SaveAsync("1-top");
        var list = _screen.GetNode<ScrollContainer>("%List");
        for (var page = 1; list.ScrollVertical < list.GetVScrollBar().MaxValue - list.Size.Y - 1; page++)
        {
            list.ScrollVertical += (int)list.Size.Y - 200;
            await SaveAsync($"{page + 1}-list");
        }
        list.ScrollVertical = 0;
        ((Button)_screen.FindChild("BotMatch", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        ((Button)_screen.FindChild("ChangeName", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        await SaveAsync("8-name");
        ((LineEdit)_screen.FindChild("Input", owned: false)).Text = "Runiarz";
        ((Button)_screen.FindChild("Save", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        await SaveAsync("9-renamed");
        ((Button)_screen.FindChild("ChangeName", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
        await SaveAsync("9-wait");
        GetTree().Quit();

        async Task SaveAsync(string name)
        {
            await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        }
    }

    private static string? Argument(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
}
