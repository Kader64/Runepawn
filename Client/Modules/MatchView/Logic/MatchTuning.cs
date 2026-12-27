namespace Runepawn.Client.MatchView.Logic;

/// <summary>Animation times in seconds. They change only how the match looks.</summary>
internal static class MatchTuning
{
    public const double StepSeconds = 0.17;
    public const double DiceRestSeconds = 0.35;
    public const double AppearSeconds = 0.25;
    public const double ObjectSeconds = 0.5;
    public const double EffectSeconds = 0.4;
    /// <summary>Time to read which potion was drawn.</summary>
    public const double PotionSeconds = 0.8;
    public const double TurnSeconds = 0.25;

    // The screen before a match. The server adds 4 s to the first turn for it.
    public const double IntroAppearSeconds = 0.25;
    /// <summary>How much longer the players may be waited for while the board is still being prepared.</summary>
    public const double IntroPreparationSeconds = 3;
    /// <summary>One player comes in from outside the screen.</summary>
    public const double IntroSlideSeconds = 0.5;
    /// <summary>With more than two players each one starts this long after the one before.</summary>
    public const double IntroNextPlayerSeconds = 0.22;
    public const double IntroVersusSeconds = 0.3;
    /// <summary>Everybody is still bright.</summary>
    public const double IntroPauseSeconds = 0.35;
    /// <summary>The players who do not start get dark, all at once.</summary>
    public const double IntroDimSeconds = 0.5;
    /// <summary>Time to see who starts, after everything has stopped moving.</summary>
    public const double IntroResultSeconds = 1;
    /// <summary>The screen opens between the players and uncovers the board.</summary>
    public const double IntroLeaveSeconds = 0.8;

    public const double AnnouncementSeconds = 1.6;

    // Key moments of the effect scenes, from Assets/Effects/README.md. The pawn changes exactly then.
    public const double CaptureMoment = 0.1;
    public const double LeaveBaseMoment = 0.42;

    /// <summary>A pawn gets smaller in home.</summary>
    public const double EnterHomeSeconds = 0.4;

    /// <summary>A trap or a fire grows out of its tile, or disappears in it.</summary>
    public const double ObjectGrowSeconds = 0.25;

    // The end of a match.
    /// <summary>Confetti over a home before the window about the place.</summary>
    public const double CelebrationSeconds = 1;
    /// <summary>Time to read that the last round is over.</summary>
    public const double TimeUpSeconds = 1;
    public const double VictorySeconds = 2;
    public const double DefeatSeconds = 1.5;
    /// <summary>The camera reaches the home of the winner.</summary>
    public const double EndingCameraSeconds = 0.8;

    /// <summary>Key moment of an effect scene that does not name its own.</summary>
    public const double DefaultMoment = 0.5;
    /// <summary>A pawn vanishes this long before it stands somewhere else.</summary>
    public const double VanishSeconds = 0.1;

    /// <summary>Time to see the marked pawn before the game makes the only possible move.</summary>
    public const double OnlyMoveSeconds = 0.6;

    /// <summary>Time to read that the die counts twice from now on, or that this is the last round.</summary>
    public const double RoundNewsSeconds = 1.1;

    /// <summary>The counter of rounds also shows the limit in this many last rounds.</summary>
    public const int EndingRounds = 10;
    /// <summary>In this many last rounds the counter is red.</summary>
    public const int LastRounds = 3;

    /// <summary>Playback speed while more messages are waiting.</summary>
    public const float CatchUpSpeed = 3;

    /// <summary>A shorter break of the connection shows only a bar, a longer one the window about the disconnection.</summary>
    public const int OfflineWindowMs = 3_000;

    /// <summary>Length of a full time bar. The time itself always comes from the server.</summary>
    public const int FullTurnMs = 15_000;
}
