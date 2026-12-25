using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Match;

namespace Runepawn.Server.GameSession;

/// <summary>What GameSession remembers about one seat of a match.</summary>
/// <param name="isBot">The seat belongs to a bot from the start. It gets no messages and nobody can take it over.</param>
internal sealed class Seat(int index, PlayerSummary player, bool isBot)
{
    public int Index { get; } = index;
    public PlayerSummary Player { get; } = player;
    public bool IsBot { get; } = isBot;
    public SeatController Controller { get; set; } = isBot ? SeatController.Bot : SeatController.Player;
    public bool HasJoined { get; set; }

    /// <summary>The player left for good. The bot plays for them and they are told nothing more.</summary>
    public bool HasLeft { get; set; }

    /// <summary>When the bot takes over, <c>null</c> without a warning.</summary>
    public TimeSpan? WarningEnds { get; set; }

    /// <summary>When a player who is away is out of the match, <c>null</c> when the bot does not stand in for anyone who may return.</summary>
    public TimeSpan? ReturnEnds { get; set; }

    /// <summary>Number of the last event sent to this player.</summary>
    public long LastEvent { get; set; }

    /// <summary>Number of the last decision this player was asked for.</summary>
    public long LastActionNumber { get; set; }

    /// <summary>Decisions made by the player. The server made the other ones up to <see cref="LastActionNumber"/>.</summary>
    public HashSet<long> AcceptedActions { get; } = [];

    /// <summary>Enemy pawns captured, own pawns lost and pawns brought home, until the player left for good.</summary>
    public (int Captured, int Lost, int Home) Score { get; set; }
}
