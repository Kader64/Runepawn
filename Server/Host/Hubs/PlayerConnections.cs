using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Runepawn.Contracts.Common;
using Runepawn.Server.Host.Auth;

namespace Runepawn.Server.Host.Hubs;

/// <summary>
/// Counts the open connections of each player. After a network change the old connection can close later than
/// the new one opens, and the player is then still connected.
/// </summary>
internal sealed class PlayerConnections
{
    private readonly ConcurrentDictionary<PlayerId, int> _counts = new();

    /// <returns><c>true</c> when the player had no connection before.</returns>
    public bool AddAndCheckFirst(PlayerId player) => _counts.AddOrUpdate(player, 1, (_, count) => count + 1) == 1;

    /// <returns><c>true</c> when this was the player's last connection.</returns>
    public bool RemoveAndCheckLast(PlayerId player)
    {
        _counts.AddOrUpdate(player, 0, (_, count) => count - 1);
        // Removes the entry only if it is still zero, so a connection opened in the meantime is not lost.
        return _counts.TryRemove(KeyValuePair.Create(player, 0));
    }
}

/// <summary>Lets SignalR address all connections of a player by the player's ID.</summary>
internal sealed class PlayerUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.FindPlayerId()?.ToString();
}
