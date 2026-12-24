using System.Security.Cryptography;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;
using Runepawn.Tests;
using Xunit;

namespace Runepawn.Server.Identity.Tests;

/// <summary>In a database of its own, because the limit counts the accounts of all players.</summary>
public sealed class NewAccountLimitTests(Database database) : IClassFixture<Database>
{
    [Fact]
    public async Task Too_many_new_accounts_have_to_wait_but_players_still_log_in()
    {
        await using var module = await TestModule.StartAsync(database.ConnectionString);
        var player = NewDevice();
        Assert.Null(await LoginAsync(player));
        for (var i = 1; i < IdentityService.NewAccountsPerHour; i++) Assert.Null(await LoginAsync(NewDevice()));

        Assert.Equal(ErrorCode.ServerUnavailable, await LoginAsync(NewDevice()));
        Assert.Null(await LoginAsync(player));

        module.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Null(await LoginAsync(NewDevice()));

        async Task<ErrorCode?> LoginAsync(GuestLoginRequest device) =>
            (await module.Identity.LoginAsGuestAsync(device)).Error?.Code;
    }

    private static GuestLoginRequest NewDevice() =>
        new(Guid.NewGuid(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
}
