using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;

namespace Runepawn.Server.GameSession;

/// <summary>What GameSession remembers about one player of a match.</summary>
internal sealed class Seat(int index, PlayerSummary player)
{
    public int Index { get; } = index;
    public PlayerSummary Player { get; } = player;
    public SeatController Controller { get; set; } = SeatController.Player;
    public bool HasJoined { get; set; }

    /// <summary>The player left for good. The bot plays for them and they are told nothing more.</summary>
    public bool HasLeft { get; set; }

    /// <summary>When the bot takes over, <c>null</c> without a warning.</summary>
    public TimeSpan? WarningEnds { get; set; }

    /// <summary>Number of the last event sent to this player.</summary>
    public long LastEvent { get; set; }

    /// <summary>Number of the last decision this player was asked for.</summary>
    public long LastActionNumber { get; set; }

    /// <summary>Decisions made by the player. The server made the other ones up to <see cref="LastActionNumber"/>.</summary>
    public HashSet<long> AcceptedActions { get; } = [];
}
