namespace Runepawn.Server.GameSession;

/// <param name="Turn">Time for one decision of the player. Every action starts it again.</param>
/// <param name="Warning">From the inactivity warning until the bot takes over.</param>
/// <param name="Return">How long the bot holds the seat for a player who is away. Then the player is out of the match.</param>
/// <param name="Join">How long the first turn waits for players who are still loading the match.</param>
/// <param name="Intro">Added to the first turn, because the client first shows the players and who starts.</param>
/// <param name="BotDecision">Pause before each action of the bot, so that the opponent can follow it.</param>
/// <param name="Save">After this time the result is given up, because the players cannot search again until it is saved.</param>
internal sealed record MatchTiming(
    TimeSpan Turn, TimeSpan Warning, TimeSpan Return, TimeSpan Join, TimeSpan Intro, TimeSpan BotDecision, TimeSpan Save)
{
    public static readonly MatchTiming Default = new(
        Turn: TimeSpan.FromSeconds(10),
        Warning: TimeSpan.FromSeconds(30),
        Return: TimeSpan.FromMinutes(2),
        Join: TimeSpan.FromSeconds(10),
        Intro: TimeSpan.FromSeconds(4),
        BotDecision: TimeSpan.FromSeconds(1.5),
        Save: TimeSpan.FromSeconds(5));
}
