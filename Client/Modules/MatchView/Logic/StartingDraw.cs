namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// The light that goes around the players before a match and stops on the one drawn by the server. It starts fast and slows down,
/// like a wheel of fortune.
/// </summary>
internal static class StartingDraw
{
    /// <summary>How many times the light goes to the next player.</summary>
    public const int Jumps = 10;
    /// <summary>How much longer the light stays on every next player.</summary>
    private const double Slowdown = 1.2;

    /// <param name="progress">From 0 to 1. The last jump is at 1.</param>
    public static int JumpAt(float progress) =>
        progress >= 1 ? Jumps : (int)Math.Log(1 + progress * (Math.Pow(Slowdown, Jumps) - 1), Slowdown);

    /// <summary>Who has the light after this jump, as an index of the players.</summary>
    public static int PlayerAt(int jump, int players, int starting) => ((starting + jump - Jumps) % players + players) % players;
}
