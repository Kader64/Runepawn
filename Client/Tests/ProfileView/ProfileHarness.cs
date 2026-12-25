using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.ProfileView;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.ProfileView;

/// <summary>What the profile gets from App and Network, with <see cref="FakeServer"/> in place of the server.</summary>
internal static class ProfileHarness
{
    private static Localizer? _texts;

    public static ProfileScreen Create(FakeServer server, IClientEventBus events)
    {
        if (_texts is null) (_texts = new Localizer()).Load(["res://App/Translations", "res://Ui/Translations", "res://Modules/ProfileView/Translations"]);
        var screen = GD.Load<PackedScene>("res://Modules/ProfileView/ProfileScreen.tscn").Instantiate<ProfileScreen>();
        screen.Initialize(new ServiceCollection()
            .AddSingleton<IProfileClient>(server)
            .AddSingleton<ILoadoutClient>(server)
            .AddSingleton<IEconomyClient>(server)
            .AddSingleton<ILocalizer>(_texts)
            .AddSingleton(events)
            .BuildServiceProvider());
        return screen;
    }
}
