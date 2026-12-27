using Microsoft.Extensions.Logging;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Identity;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.GameSession;

/// <summary>Creates the match for paired players. Every failure is published, because Matchmaking holds the players until then.</summary>
internal sealed class MatchCreator(
    LiveMatches matches, ILoadoutService loadouts, IPlayerDirectory directory, IGameRules rules, IBotPlayer bot,
    IRandomness random, MatchTiming timing, IServerEventBus events, ILogger<MatchCreator> logger) : IServerEventHandler<MatchFound>
{
    public async Task HandleAsync(MatchFound found, CancellationToken cancellationToken)
    {
        try
        {
            await CreateAsync(found, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Match {Match} could not be created.", found.Match);
            await events.PublishAsync(
                new MatchCreationFailed(found.Match, found.Players, new Error(ErrorCode.MatchCreationFailed)), CancellationToken.None);
        }
    }

    private async Task CreateAsync(MatchFound found, CancellationToken cancellationToken)
    {
        var players = new List<PlayerSummary>();
        var seats = new List<MatchLoadout>();
        foreach (var player in found.Players)
        {
            players.Add(await directory.FindAsync(player, cancellationToken)
                ?? throw new InvalidOperationException($"Player {player} does not exist."));
            var loadout = await loadouts.GetMatchLoadoutAsync(player, cancellationToken);
            seats.Add(loadout.Value ?? throw new InvalidOperationException($"The loadout of {player} cannot be used: {loadout.Error}"));
        }

        // The name is the same in every language.
        PlayerSummary[] bots = [.. Enumerable.Range(1, found.Bots)
            .Select(number => new PlayerSummary(PlayerId.New(), found.Bots == 1 ? "Bot" : $"Bot {number}"))];
        seats.AddRange(bots.Select(_ => loadouts.CreateBotLoadout()));

        var opening = rules.CreateGame(new MatchSetup(seats, random.Next(0, seats.Count - 1)));
        matches.Start(new MatchFlow(found.Match, found.Mode, players, bots, opening, rules, bot, random, timing, logger));
    }
}
