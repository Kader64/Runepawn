using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Contracts.Client;
using Xunit;

namespace Runepawn.Client.Tests.App;

public sealed class StartupTests
{
    [Fact]
    public void Modules_register_without_conflicts() =>
        ClientModules.AddAll(new ModuleRegistry(new ServiceCollection(), new Uri("http://localhost")));

    [Fact]
    public void Screen_can_be_registered_once()
    {
        var registry = new ModuleRegistry(new ServiceCollection(), new Uri("http://localhost"));
        registry.AddScreen(ScreenId.Home, "res://a.tscn");

        Assert.Throws<InvalidOperationException>(() => registry.AddScreen(ScreenId.Home, "res://b.tscn"));
    }

    [Theory]
    [InlineData("192.168.0.10:8080", "http://192.168.0.10:8080/")]
    [InlineData(" https://game.example ", "https://game.example/")]
    public void Server_address_is_accepted(string text, string expected)
    {
        Assert.True(ServerAddress.TryParse(text, out var url));
        Assert.Equal(expected, url.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("ftp://server")]
    [InlineData("http://")]
    public void Wrong_server_address_is_rejected(string? text) => Assert.False(ServerAddress.TryParse(text, out _));

    [Fact]
    public void Command_line_value_is_found_by_its_full_name() =>
        Assert.Equal("Match", CommandLine.Find(["--screenshot=a.png", "--screen=Match"], "screen"));
}
