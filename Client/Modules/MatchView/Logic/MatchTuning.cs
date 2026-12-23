namespace Runepawn.Client.MatchView.Logic;

/// <summary>Animation times in seconds. They change only how the match looks.</summary>
internal static class MatchTuning
{
    public const double StepSeconds = 0.17;
    public const double DiceSeconds = 0.9;
    public const double DiceRestSeconds = 0.35;
    public const double LeaveBaseSeconds = 0.45;
    public const double CaptureSeconds = 0.6;
    public const double TeleportSeconds = 0.6;
    public const double AbilitySeconds = 0.5;
    public const double EffectSeconds = 0.4;
    public const double TurnSeconds = 0.25;
    public const double IntroBannerSeconds = 1.1;
    public const double IntroDrawSeconds = 1.4;
    public const double IntroResultSeconds = 0.9;
    public const double AnnouncementSeconds = 1.6;

    /// <summary>Playback speed while more messages are waiting.</summary>
    public const float CatchUpSpeed = 3;

    /// <summary>Length of a full time bar. The time itself always comes from the server.</summary>
    public const int FullTurnMs = 20_000;
}
