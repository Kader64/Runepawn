using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Logic;

internal enum RoundStage
{
    Calm,
    /// <summary>The die counts twice.</summary>
    Double,
    /// <summary>The match ends soon.</summary>
    Ending,
    /// <summary>The very last rounds.</summary>
    Last,
}

/// <summary>What the counter of rounds says. The rounds themselves come from the server.</summary>
/// <param name="ToDouble">Rounds until the die counts twice, only shortly before it.</param>
/// <param name="Left">Rounds left with the current one, only when the match ends soon.</param>
internal readonly record struct RoundInfo(int Round, RoundStage Stage, bool IsDouble, int? ToDouble, int? Left)
{
    public static RoundInfo Of(GameView view) => Of(view.Round, view.DoubleMovesFromRound, view.LastRound);

    public static RoundInfo Of(int round, int? doubleFrom, int? last)
    {
        var isDouble = round >= doubleFrom;
        int? toDouble = doubleFrom - round is > 0 and <= MatchTuning.RoundsBeforeDouble and var wait ? wait : null;
        int? left = last - round + 1 is > 0 and <= MatchTuning.EndingRounds and var rest ? rest : null;
        var stage = left <= MatchTuning.LastRounds ? RoundStage.Last
            : left is not null ? RoundStage.Ending
            : isDouble ? RoundStage.Double
            : RoundStage.Calm;
        return new RoundInfo(round, stage, isDouble, toDouble, left);
    }
}
