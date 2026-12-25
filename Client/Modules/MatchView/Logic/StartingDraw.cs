namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// The light that goes around the players before a match and stops on the one drawn by the server. It is slow enough to follow:
/// two players must not seem to flicker.
/// </summary>
internal static class StartingDraw
{
    /// <summary>How many times the light goes to the next player.</summary>
    public const int Jumps = 9;
    /// <summary>From 0 for an even pace to 1 for a light that stops at the end.</summary>
    private const float Slowdown = 0.4f;

    /// <param name="progress">From 0 to 1. The last jump is at 1.</param>
    public static int JumpAt(float progress) =>
        progress >= 1 ? Jumps : (int)(Jumps * progress * (1 + Slowdown - Slowdown * progress));

    /// <summary>Who has the light after this jump, as an index of the players.</summary>
    public static int PlayerAt(int jump, int players, int starting) => ((starting + jump - Jumps) % players + players) % players;
}
