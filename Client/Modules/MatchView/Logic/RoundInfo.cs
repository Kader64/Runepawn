using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

internal enum RoundStage
{
    Calm,
    /// <summary>The match ends soon.</summary>
    Ending,
    /// <summary>The very last rounds.</summary>
    Last,
}

/// <summary>What the counter of rounds says. The rounds themselves come from the server.</summary>
/// <param name="Limit">The last round, only when the match ends soon.</param>
internal readonly record struct RoundInfo(int Round, RoundStage Stage, int? Limit)
{
    public static RoundInfo Of(GameView view) => Of(view.Round, view.LastRound);

    public static RoundInfo Of(int round, int? last)
    {
        int? left = last - round + 1 is > 0 and <= MatchTuning.EndingRounds and var rest ? rest : null;
        var stage = left <= MatchTuning.LastRounds ? RoundStage.Last
            : left is not null ? RoundStage.Ending
            : RoundStage.Calm;
        return new RoundInfo(round, stage, left is null ? null : last);
    }
}
