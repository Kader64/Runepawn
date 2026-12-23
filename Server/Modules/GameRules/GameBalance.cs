namespace Runepawn.Server.GameRules;

/// <summary>Balance numbers of the abilities. The number of uses comes from the loadout definitions instead.</summary>
internal sealed record GameBalance
{
    public static readonly GameBalance Default = new();

    /// <summary>Tiles added to a move by Scent.</summary>
    public int ScentBonusSteps { get; init; } = 1;

    /// <summary>How far an enemy sees the Assassin for Backstab, in tiles.</summary>
    public int BackstabSightRange { get; init; } = 3;

    /// <summary>Turns of the poisoned pawn's owner until the poison captures it.</summary>
    public int PoisonTurns { get; init; } = 6;
}
