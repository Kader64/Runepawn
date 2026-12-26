using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Contracts.Game;

/// <summary>Board dimensions, shared by GameRules, Bot and MatchView.</summary>
public static class Board
{
    public const int TrackLength = 40;
    /// <summary>Track tiles on one pawn's path, including the start tile.</summary>
    public const int TrackTilesPerPawn = 39;
    /// <summary>Value of <see cref="PawnState.Steps"/> in Home.</summary>
    public const int HomeSteps = TrackTilesPerPawn;
    public const int PawnsPerPlayer = 4;

    /// <summary>Track tiles where the path turns.</summary>
    public static readonly IReadOnlyList<int> TrackCorners = [3, 7, 9, 13, 17, 19, 23, 27, 29, 33, 37, 39];

    public const int MinPlayers = 2;
    public const int MaxPlayers = 4;

    /// <summary>
    /// Start tiles by the number of players. The list index is the seat number. Seats follow each other clockwise, which is also
    /// the order of turns. Two players sit opposite each other, three leave one side of the board empty.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, IReadOnlyList<int>> StartTiles = new Dictionary<int, IReadOnlyList<int>>
    {
        [2] = [0, 20],
        [3] = [0, 10, 20],
        [4] = [0, 10, 20, 30],
    };

    /// <summary>Start tiles in 1v1. The list index is the seat number.</summary>
    public static readonly IReadOnlyList<int> DuelStartTiles = StartTiles[2];
}

[JsonConverter(typeof(JsonStringEnumConverter<PawnZone>))]
public enum PawnZone
{
    StartBase,
    Track,
    Home,
}

/// <param name="Index">0–39 on the Track. 0–3 in Home, in the order in which the pawns of the player came there. Always 0 in StartBase.</param>
public readonly record struct PawnLocation(PawnZone Zone, int Index);

/// <summary>A specific pawn in a match.</summary>
/// <param name="Seat">The owner's seat number, from 0.</param>
/// <param name="Slot">Position in the loadout, 0–3.</param>
public readonly record struct PawnRef(int Seat, int Slot);

/// <param name="TurnsLeft">
/// Turns of the owner of the affected pawn, the number that players see. Decreases at the end of their turn, so an effect applied in that
/// turn counts it too, unless <see cref="FromNextTurn"/>. An effect that works on the next moves of the pawn, such as speed, has the number of
/// those moves here instead, and only they decrease it. <c>null</c> when it does not end by itself.
/// </param>
/// <param name="Source">Pawn that applied the effect.</param>
public sealed record StatusEffect(StatusEffectId Id, int? TurnsLeft, PawnRef Source)
{
    /// <summary>Applied in the turn of the pawn's owner, but this turn does not count. <c>false</c> again when it ends.</summary>
    public bool FromNextTurn { get; init; }

    /// <summary>
    /// How many times stronger the effect is than usual, e.g. 3 for speed that adds 3 times as many tiles. Players see it as x3, and nothing for 1.
    /// It does not change while the effect lasts.
    /// </summary>
    public int Power { get; init; } = 1;
}

/// <param name="Steps">Tiles travelled from the start tile: 0 is the start tile, <see cref="Board.HomeSteps"/> is Home, <c>null</c> is StartBase.</param>
/// <param name="AbilityUsesLeft"><c>null</c> means unlimited, and in <see cref="GameView"/> it can also be a value hidden from the viewer.</param>
/// <param name="LeftBaseThisTurn">The pawn left StartBase this turn, so it cannot use its ability.</param>
/// <param name="AbilityUses">Uses the pawn gets back when it is captured. <c>null</c> means unlimited.</param>
/// <param name="AbilityCooldownTurns">Length of the cooldown that starts with each use in this match, <c>null</c> when there is none.</param>
/// <param name="AbilityCooldownLeft">
/// The owner's turns until the ability can be used again, 0 when it is ready. Decreases at the start of their turn. A capture ends it.
/// In <see cref="GameView"/> it is always 0 for an enemy ability whose use is hidden.
/// </param>
/// <param name="Stacks">Collected by the pawn's ability, e.g. souls. A capture sets it to 0.</param>
public sealed record PawnState(
    PawnRef Pawn,
    PawnTypeId Type,
    PawnLocation Location,
    int? Steps,
    int? AbilityUsesLeft,
    bool LeftBaseThisTurn,
    IReadOnlyList<StatusEffect> Effects,
    int? AbilityUses = null,
    int? AbilityCooldownTurns = null,
    int AbilityCooldownLeft = 0,
    int Stacks = 0)
{
    /// <summary>The most stacks the pawn can have in this match. <c>null</c> when there is no limit or its ability collects nothing.</summary>
    public int? MaxStacks { get; init; }

    /// <summary>
    /// <see cref="Steps"/> before the last move that the pawn's own player made with it: by a roll, a charge or a teleport. What enemies do to the
    /// pawn is not such a move. <c>null</c> when it has not moved since it left StartBase, or when that move was turned back.
    /// </summary>
    public int? StepsBeforeMove { get; init; }
}

/// <param name="CommanderUsesLeft">For the rest of the match. <c>null</c> as in <see cref="PawnState.AbilityUsesLeft"/>.</param>
/// <param name="CommanderCooldownTurns">As <see cref="PawnState.AbilityCooldownTurns"/>.</param>
/// <param name="CommanderCooldownLeft">As <see cref="PawnState.AbilityCooldownLeft"/>.</param>
public sealed record SeatState(
    int Seat,
    CommanderId Commander,
    int? CommanderUsesLeft,
    IReadOnlyList<PawnState> Pawns,
    int? CommanderCooldownTurns = null,
    int CommanderCooldownLeft = 0)
{
    /// <summary>Effects that wait for the next pawn that the player moves by a roll. Each kind is there at most once.</summary>
    public IReadOnlyList<StatusEffectId> WaitingEffects { get; init; } = [];

    /// <summary>
    /// Rolls of the player's next turns that are still left to chance. 0 means that the next one is a guaranteed 6, <c>null</c>
    /// that a pawn is on the board, so nothing is guaranteed.
    /// </summary>
    public int? TurnsToSureSix { get; init; }

    /// <summary>Enemy pawns that the player has captured in the match, by a move or by an ability.</summary>
    public int Captures { get; init; }
}

public sealed record TrapState(PawnRef Owner, int TrackIndex);

/// <summary>A burning tile that an Inferno left behind. It captures every enemy that stops on it.</summary>
/// <param name="TurnsLeft">Decreases when a turn of the owner's player starts. The fire goes out at 0.</param>
public sealed record FireState(PawnRef Owner, int TrackIndex, int TurnsLeft);

[JsonConverter(typeof(JsonStringEnumConverter<TurnPhase>))]
public enum TurnPhase
{
    /// <summary>Before a roll, including the extra one.</summary>
    BeforeRoll,
    /// <summary>After the roll: choosing a pawn, curing or rerolling.</summary>
    ChooseMove,
    /// <summary>After the move: ACTIVE abilities or ending the turn.</summary>
    AfterMove,
    /// <summary>The match is over, there are no legal actions.</summary>
    Finished,
}

/// <summary>
/// Full match state. Only the server knows it.
/// Players and the bot only ever get <see cref="GameView"/>.
/// </summary>
/// <param name="FinishedSeats">Players with all pawns in Home, the winner first. They have no more turns.</param>
/// <param name="RollIsFinal">The result comes from a reroll, so it cannot be rerolled again.</param>
/// <param name="RollOnlyFor">The only pawn that may use the current extra roll, <c>null</c> when every pawn may.</param>
public sealed record GameState(
    int ActiveSeat,
    int TurnNumber,
    TurnPhase Phase,
    int? Roll,
    bool RollIsFinal,
    IReadOnlyList<SeatState> Seats,
    IReadOnlyList<TrapState> Traps,
    IReadOnlyList<int> FinishedSeats,
    PawnRef? RollOnlyFor = null)
{
    public IReadOnlyList<FireState> Fires { get; init; } = [];

    /// <summary>Every round begins with this seat, or with the next one still playing.</summary>
    public int StartingSeat { get; init; }

    /// <inheritdoc cref="GameView.Round"/>
    public int Round { get; init; } = 1;

    /// <summary>
    /// All seats from the first place to the last, empty until the match is over. After the last round it also has places for
    /// those who are not in <see cref="FinishedSeats"/>.
    /// </summary>
    public IReadOnlyList<int> Places { get; init; } = [];
}

/// <summary>State as seen by one player.</summary>
/// <param name="Roll">Dice result in the <see cref="TurnPhase.ChooseMove"/> phase, otherwise <c>null</c>.</param>
/// <param name="Traps">Traps of all players.</param>
/// <param name="FinishedSeats">As in <see cref="GameState"/>.</param>
/// <param name="RollOnlyFor">As in <see cref="GameState"/>.</param>
public sealed record GameView(
    int ViewerSeat,
    int ActiveSeat,
    int TurnNumber,
    TurnPhase Phase,
    int? Roll,
    IReadOnlyList<SeatState> Seats,
    IReadOnlyList<TrapState> Traps,
    IReadOnlyList<int> FinishedSeats,
    PawnRef? RollOnlyFor = null)
{
    /// <summary>Burning tiles of all players.</summary>
    public IReadOnlyList<FireState> Fires { get; init; } = [];

    /// <summary>
    /// Number of the current round, from 1, the same for everyone. In a round every player who has not finished has one turn, also
    /// one lost to a stun. An extra roll belongs to the same turn.
    /// </summary>
    public int Round { get; init; } = 1;

    /// <summary>The match ends after this round. <c>null</c> when it has no limit.</summary>
    public int? LastRound { get; init; }
}

/// <summary>Data needed to create a match.</summary>
/// <param name="Seats">The list index is the seat number.</param>
/// <param name="StartingSeat">Drawn at random by GameSession.</param>
public sealed record MatchSetup(IReadOnlyList<MatchLoadout> Seats, int StartingSeat);
