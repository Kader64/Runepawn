using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Logic;

/// <summary>Animation times in seconds. They change only how the match looks.</summary>
internal static class MatchTuning
{
    public const double StepSeconds = 0.17;
    public const double DiceSeconds = 0.9;
    public const double DiceRestSeconds = 0.35;
    public const double AppearSeconds = 0.25;
    public const double AbilitySeconds = 0.5;
    public const double EffectSeconds = 0.4;
    public const double TurnSeconds = 0.25;
    public const double IntroBannerSeconds = 1.1;
    public const double IntroDrawSeconds = 1.4;
    public const double IntroResultSeconds = 0.9;
    public const double AnnouncementSeconds = 1.6;

    // Key moments of the effect scenes, from Assets/Effects/README.md. The pawn changes exactly then.
    public const double CaptureMoment = 0.1;
    public const double LeaveBaseMoment = 0.42;
    public const double EnterHomeMoment = 0.42;
    /// <summary>The second roll starts here.</summary>
    public const double CommanderMoment = 0.45;
    private const double TeleportMoment = 0.52;
    private const double BackstabMoment = 0.1;
    private const double ToxicShotMoment = 0.3;
    private const double PlaceTrapMoment = 0.36;

    /// <summary>How long a pawn takes to vanish before it stands somewhere else.</summary>
    public static double VanishSeconds(AbilityId? ability) => ability == Abilities.Backstab ? BackstabMoment : 0.3;

    /// <summary>From the start of the ability's effect to its result, which the next event shows.</summary>
    public static double AbilityWait(AbilityId ability) =>
        ability == Abilities.Teleport ? TeleportMoment - VanishSeconds(ability)
        : ability == Abilities.Backstab ? 0
        : ability == Abilities.ToxicShot ? ToxicShotMoment
        : ability == Abilities.PlaceTrap ? PlaceTrapMoment
        : AbilitySeconds;

    /// <summary>Playback speed while more messages are waiting.</summary>
    public const float CatchUpSpeed = 3;

    /// <summary>Length of a full time bar. The time itself always comes from the server.</summary>
    public const int FullTurnMs = 20_000;
}
