using Runepawn.Contracts.Common;
using Runepawn.Contracts.Identity;

namespace Runepawn.Server.Identity;

internal sealed class PlayerDirectory(IdentityDatabase database) : IPlayerDirectory
{
    public async Task<PlayerSummary?> FindAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        await using var command = database.Source.CreateCommand("SELECT display_name FROM identity.players WHERE id = $1");
        command.Parameters.Add(new() { Value = player.Value });
        return await command.ExecuteScalarAsync(cancellationToken) is string name ? new PlayerSummary(player, name) : null;
    }
}
