namespace Runepawn.Client.MatchView.Logic;

/// <summary>Animation times in seconds. They change only how the match looks.</summary>
internal static class MatchTuning
{
    public const double StepSeconds = 0.17;
    public const double DiceSeconds = 0.9;
    public const double DiceRestSeconds = 0.35;
    public const double AppearSeconds = 0.25;
    public const double ObjectSeconds = 0.5;
    public const double EffectSeconds = 0.4;
    /// <summary>Time to read which potion was drawn.</summary>
    public const double PotionSeconds = 0.8;
    public const double TurnSeconds = 0.25;
    public const double IntroBannerSeconds = 1.1;
    /// <summary>How much longer the players may be shown while the board is still being prepared.</summary>
    public const double IntroPreparationSeconds = 3;
    public const double IntroDrawSeconds = 1.4;
    public const double IntroResultSeconds = 0.9;
    public const double AnnouncementSeconds = 1.6;

    // Key moments of the effect scenes, from Assets/Effects/README.md. The pawn changes exactly then.
    public const double CaptureMoment = 0.1;
    public const double LeaveBaseMoment = 0.42;
    public const double EnterHomeMoment = 0.42;

    /// <summary>Key moment of an effect scene that does not name its own.</summary>
    public const double DefaultMoment = 0.5;
    /// <summary>A pawn vanishes this long before it stands somewhere else.</summary>
    public const double VanishSeconds = 0.1;

    /// <summary>Time to see the marked pawn before the game makes the only possible move.</summary>
    public const double OnlyMoveSeconds = 0.6;

    /// <summary>Time to read that the die counts twice from now on, or that this is the last round.</summary>
    public const double RoundNewsSeconds = 1.1;

    /// <summary>The counter of rounds announces double moves this many rounds earlier.</summary>
    public const int RoundsBeforeDouble = 5;
    /// <summary>The counter counts down this many last rounds.</summary>
    public const int EndingRounds = 10;
    /// <summary>In this many last rounds the counter is red.</summary>
    public const int LastRounds = 3;

    /// <summary>Playback speed while more messages are waiting.</summary>
    public const float CatchUpSpeed = 3;

    /// <summary>Length of a full time bar. The time itself always comes from the server.</summary>
    public const int FullTurnMs = 20_000;
}
