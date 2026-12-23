namespace Runepawn.Server.Bot;

/// <summary>All numbers that shape the bot's play. The unit is one tile of progress.</summary>
internal sealed record BotWeights
{
    public static readonly BotWeights Default = new();

    /// <summary>Added when a pawn reaches Home.</summary>
    public double Home { get; init; } = 15;

    /// <summary>Added for each captured pawn, on top of the progress it loses.</summary>
    public double Capture { get; init; } = 10;

    /// <summary>What a pawn in StartBase costs its owner, who has to wait for a 6.</summary>
    public double StartBase { get; init; } = 12;

    /// <summary>How much the chance of losing a pawn counts.</summary>
    public double Danger { get; init; } = 1;

    /// <summary>How much the chance of capturing an enemy later counts. Lower than danger, because the enemy moves first.</summary>
    public double Threat { get; init; } = 0.4;

    /// <summary>How much the chance that poison captures a pawn counts. Below 1, because the owner may cure it.</summary>
    public double Poison { get; init; } = 0.6;

    /// <summary>Chance that an enemy approaching a hidden trap ends up on it.</summary>
    public double TrapHitChance { get; init; } = 0.2;

    /// <summary>How far behind a trap an enemy counts as approaching it.</summary>
    public int TrapRange { get; init; } = 12;

    /// <summary>Gain that using an ability must exceed, so that limited uses are not wasted.</summary>
    public double AbilityUse { get; init; } = 3;

    /// <summary>Extra cost of an ability that takes the place of the roll.</summary>
    public double LostTurn { get; init; } = 6;

    /// <summary>The bot rerolls when every other choice is worth less than this.</summary>
    public double Reroll { get; init; } = 2;

    /// <summary>Poison length assumed when judging a shot. The real one comes from GameRules.</summary>
    public int AssumedPoisonTurns { get; init; } = 6;

    /// <summary>Fire of an Inferno without stacks, in tiles on each side. The real values of this group come from GameRules too.</summary>
    public int AssumedFireRadius { get; init; } = 2;

    /// <summary>Turns in which a pawn can still leave the fire.</summary>
    public int AssumedBurningTurns { get; init; } = 3;

    public int AssumedPullRange { get; init; } = 5;

    /// <summary>Souls of a full collection in 1v1.</summary>
    public int AssumedSouls { get; init; } = 3;

    /// <summary>What one soul or one tile of fire is worth.</summary>
    public double Stack { get; init; } = 3;

    /// <summary>Chance that a player uses a charge that would capture someone.</summary>
    public double ChargeChance { get; init; } = 0.5;

    /// <summary>Progress one pawn is expected to make per turn while trying to outrun poison.</summary>
    public double TilesPerTurn { get; init; } = 3;

    /// <summary>Choices this close to the best one are considered equal and drawn at random.</summary>
    public double SimilarScore { get; init; } = 0.5;

    /// <summary>Weight of an attack that an enemy has to roll or choose.</summary>
    /// <param name="onOwnPawn">The attacked pawn belongs to the bot.</param>
    public double Attack(bool onOwnPawn) => onOwnPawn ? Danger : Threat;
}
