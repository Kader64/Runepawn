using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.Menu;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.Menu;

/// <summary>
/// The menu without a server, for trying it by hand:
/// <c>godot --path Client res://Tests/Menu/demo.tscn -- --opponent-after=8</c>.
/// Arguments are described in the module's README.
/// </summary>
internal sealed partial class MenuDemo : Control
{
    private MenuHarness _harness = null!;

    public override void _Ready()
    {
        _harness = new MenuHarness("user://menu_demo.cfg", TimeSpan.FromMilliseconds(400));
        AddChild(_harness);
        // What App does on a phone with a camera hole.
        if (float.TryParse(CommandLine.Value("top-inset"), out var inset)) _harness.SetOffset(Side.Top, inset);
        if (float.TryParse(CommandLine.Value("bottom-inset"), out var below)) _harness.SetOffset(Side.Bottom, -below);

        var server = _harness.Server;
        if (CommandLine.Value("new-player") is null) server.CurrentPlayer = FakeServer.Player;
        if (int.TryParse(CommandLine.Value("blocked-for"), out var blocked)) server.BlockedForMs = blocked * 1000;
        if (Enum.TryParse<ErrorCode>(CommandLine.Value("login-error"), out var login)) server.LoginError = login;
        if (Enum.TryParse<ErrorCode>(CommandLine.Value("join-error"), out var join)) server.JoinError = join;

        if (int.TryParse(CommandLine.Value("pawns"), out var pawns)) server.Loadout = server.Loadout with { Pawns = [.. server.Loadout.Pawns.Take(pawns)] };
        if (CommandLine.Value("no-commander") is not null) server.Loadout = server.Loadout with { Commander = null };

        if (CommandLine.Value("language") is { } language)
        {
            var settings = _harness.Services.GetRequiredService<ISettingsStore>();
            settings.Save(settings.Current with { Language = language == "pl" ? Language.Polish : Language.English });
        }

        var opponentAfter = double.TryParse(CommandLine.Value("opponent-after"), out var seconds) ? seconds : 8;
        _harness.Events.Subscribe<SearchStarted>(_ =>
            GetTree().CreateTimer(opponentAfter).Timeout += () =>
            {
                if (server.Joins > server.Leaves) _harness.Events.Publish(new MatchReady(MatchId.New()));
            });

        if (CommandLine.Value("search-for") is { } searched && double.TryParse(searched, out var time))
        {
            // Opens the search as if it had already lasted this long.
            _harness.Events.Subscribe<SearchStarted>(_ =>
                GetTree().CreateTimer(0.1).Timeout += () => _harness.Time.Advance(TimeSpan.FromSeconds(time)));
            GetTree().CreateTimer(1).Timeout += () => _harness.Find<Button>("Play").EmitSignal(BaseButton.SignalName.Pressed);
        }

        if (CommandLine.Value("mode") is { } mode)
        {
            var option = ModeOption.All.First(o => o.NameKey.EndsWith(mode));
            GetTree().CreateTimer(0.5).Timeout += () =>
            {
                var modes = _harness.Find<ModeWindow>("Modes");
                modes.Open(new ModeChoice(option, 2));
                if (CommandLine.Value("search-for") is not null)
                    ((Button)modes.FindChild("ChooseMode", owned: false)).EmitSignal(BaseButton.SignalName.Pressed);
            };
            // Two others are already waiting, and one of them wants to start.
            _harness.Events.Subscribe<SearchStarted>(e =>
            {
                if (e.Mode != GameMode.FourPlayers) return;
                var bartek = new PlayerSummary(PlayerId.New(), "Bartek");
                var offered = double.TryParse(CommandLine.Value("search-for"), out var lasted) && lasted >= MatchSearch.OfferAfter.TotalSeconds;
                _harness.Events.Publish(new SearchProgress([bartek, FakeServer.Friend, FakeServer.Player], 4, offered ? [bartek.Player] : null, 30_000));
            });
        }
        // After the login, which clears the room.
        if (CommandLine.Value("room") is { } room) GetTree().CreateTimer(1).Timeout += () => server.SendRoom(DemoRoom(room));
        if (CommandLine.Value("press") is { } button)
            GetTree().CreateTimer(1).Timeout += () => _harness.Find<Button>(button).EmitSignal(BaseButton.SignalName.Pressed);

        if (int.TryParse(CommandLine.Value("earned"), out var crowns))
        {
            _ = int.TryParse(CommandLine.Value("earned-runes"), out var runes);
            // The server counts the rewards while the match is still on the screen.
            _harness.Services.GetRequiredService<MatchEarnings>();
            _harness.Events.Publish(new MatchRewarded(MatchId.New(), [new Reward(RewardReason.Match, crowns, runes)], 0, server.Wallet, new PlayerLevel(1, 0, 200)));
        }

        if (CommandLine.Value("offline") is not null)
            GetTree().CreateTimer(2.2).Timeout += () =>
            {
                if (int.TryParse(CommandLine.Value("tab"), out var tab)) _harness.Find<TabPager>("Pager").GoTo(tab, animate: false);
                _harness.Events.Publish(new ConnectionStateChanged(ConnectionState.Reconnecting));
            };

        if (CommandLine.Value("screenshot") is { } file) GetTree().CreateTimer(3).Timeout += () =>
        {
            GetViewport().GetTexture().GetImage().SavePng(file);
            GetTree().Quit();
        };

        _harness.Navigator.Show(Enum.TryParse<ScreenId>(CommandLine.Value("screen"), out var screen) ? screen : ScreenId.Loading);
    }

    private static Room DemoRoom(string kind)
    {
        var own = FakeServer.OwnRoom();
        var bartek = new PlayerSummary(PlayerId.New(), "Bartek");
        return kind switch
        {
            "member" => own with { Owner = FakeServer.Friend.Player, Members = [new(FakeServer.Friend, RoomMemberState.Ready), new(FakeServer.Player, RoomMemberState.NotReady), new(bartek, RoomMemberState.Away)] },
            "ready" => own with { Members = [.. own.Members, new(FakeServer.Friend, RoomMemberState.Ready), new(bartek, RoomMemberState.Ready)], Bots = 1, CanStart = true },
            "bots" => own with { Bots = 1, CanStart = true },
            "waiting" => own with { Members = [.. own.Members, new(FakeServer.Friend, RoomMemberState.NotReady)], Bots = 1 },
            _ => own,
        };
    }

    public override void _Process(double delta) => _harness.Time.Advance(TimeSpan.FromSeconds(delta));
}
