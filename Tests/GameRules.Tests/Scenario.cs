using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Server.GameRules;
using Xunit;

namespace Runepawn.Server.GameRules.Tests;

using Abilities = Runepawn.Contracts.Common.Abilities;

/// <summary>Places named after the board size, so that the tests hold for a board of any length.</summary>
internal static class Places
{
    /// <summary>Start tile of seat 1, opposite tile 0. Checked against <see cref="Board.DuelStartTiles"/>.</summary>
    public const int EnemyStart = Board.TrackLength / 2;

    /// <summary>Steps of a pawn on its last track tile and on its first home lane tile.</summary>
    public const int LastTrackStep = Board.TrackTilesPerPawn - 1;
    public const int FirstLaneStep = Board.TrackTilesPerPawn;
}

/// <summary>
/// A match set up by hand. Seat 0 starts on tile 0 and moves first, seat 1 on <see cref="Places.EnemyStart"/>.
/// Pawns are placed by the tile index of the track, so both seats use the same numbers.
/// </summary>
internal sealed class Scenario
{
    public static readonly Rulebook Rulebook = Rulebook.Create(GameBalance.Load());
    private static readonly IGameRules DefaultRules = new GameRulesEngine(Rulebook);

    private readonly IGameRules _rules;

    private static readonly PawnTypeId[] DefaultPawns = [PawnTypes.Wizard, PawnTypes.Poisoner, PawnTypes.Trapper, PawnTypes.Assassin];

    public GameState State { get; set; }

    /// <summary>Events of the last action.</summary>
    public IReadOnlyList<EmittedEvent> Emitted { get; private set; } = [];
    public IReadOnlyList<GameEvent> Events => [.. Emitted.Select(e => e.Event)];

    /// <param name="mine">Pawns of seat 0. Missing ones are filled with other types that stay in the start base.</param>
    /// <param name="rules">Other rules than those of the game, to test parts that no character uses yet.</param>
    public Scenario(PawnTypeId[]? mine = null, PawnTypeId[]? theirs = null, Rulebook? rules = null)
    {
        _rules = rules is null ? DefaultRules : new GameRulesEngine(rules);
        State = _rules.CreateGame(new MatchSetup([Catalog.Loadout(Fill(mine)), Catalog.Loadout(Fill(theirs))], 0)).State;
        // Most tests are not about the commander, and a possible reroll would keep the turn open.
        WithRerolls(0);
    }

    public IReadOnlyList<LegalAction> Legal => _rules.GetLegalActions(State);

    public PawnRef Mine(PawnTypeId type) => Find(0, type);
    public PawnRef Theirs(PawnTypeId type) => Find(1, type);
    public PawnState this[PawnRef pawn] => State.Seats[pawn.Seat].Pawns[pawn.Slot];

    public Scenario OnTrack(PawnRef pawn, int tile)
    {
        var steps = (tile - Board.DuelStartTiles[pawn.Seat] + Board.TrackLength) % Board.TrackLength;
        Assert.True(steps < Board.TrackTilesPerPawn, "This tile is not on the pawn's path.");
        return At(pawn, steps);
    }

    public Scenario At(PawnRef pawn, int steps) =>
        Set(this[pawn] with { Steps = steps, Location = Track.Locate(pawn.Seat, steps) });

    public Scenario Set(PawnState pawn)
    {
        var seats = State.Seats.ToArray();
        var pawns = seats[pawn.Pawn.Seat].Pawns.ToArray();
        pawns[pawn.Pawn.Slot] = pawn;
        seats[pawn.Pawn.Seat] = seats[pawn.Pawn.Seat] with { Pawns = pawns };
        State = State with { Seats = seats };
        return this;
    }

    public Scenario WithRerolls(int uses)
    {
        State = State with { Seats = [.. State.Seats.Select(seat => seat with { CommanderUsesLeft = uses })] };
        return this;
    }

    public Scenario WithTrap(PawnRef owner, int tile)
    {
        State = State with { Traps = [.. State.Traps, new TrapState(owner, tile)] };
        return Set(this[owner] with { AbilityUsesLeft = this[owner].AbilityUsesLeft - 1 });
    }

    public Scenario WithPoison(PawnRef pawn, PawnRef source, int turnsLeft = 6) =>
        Set(this[pawn] with { Effects = [new StatusEffect(StatusEffects.Poison, turnsLeft, source)] });

    public Scenario TurnOf(int seat)
    {
        State = State with { ActiveSeat = seat };
        return this;
    }

    public Scenario Do(GameAction action, int? dice = null)
    {
        var result = _rules.Apply(State, State.ActiveSeat, action, dice);
        Assert.True(result.IsSuccess, $"{result.Error}");
        (State, Emitted) = (result.Value.State, result.Value.Events);
        return this;
    }

    public Scenario Roll(int dice) => Do(new RollDice(), dice);
    public Scenario Move(PawnRef pawn) => Do(new MovePawn(pawn));
    public Scenario Use(PawnRef pawn, PawnRef? target = null) => Do(new UseAbility(pawn, target));

    /// <summary>The current player rolls a 1 and has nothing to move or use.</summary>
    public Scenario PassTurn()
    {
        var seat = State.ActiveSeat;
        Roll(1);
        Assert.NotEqual(seat, State.ActiveSeat);
        return this;
    }

    public bool Can(GameAction action) => Legal.Any(legal => legal.Action == action);
    public LegalAction Preview(GameAction action) => Assert.Single(Legal, legal => legal.Action == action);
    public T Single<T>() where T : GameEvent => Assert.Single(Events.OfType<T>());

    public void AssertInBase(PawnRef pawn)
    {
        Assert.Equal(new PawnLocation(PawnZone.StartBase, 0), this[pawn].Location);
        Assert.Null(this[pawn].Steps);
    }

    public void AssertOnTrack(PawnRef pawn, int tile) => Assert.Equal(new PawnLocation(PawnZone.Track, tile), this[pawn].Location);

    private PawnRef Find(int seat, PawnTypeId type) => State.Seats[seat].Pawns.Single(pawn => pawn.Type == type).Pawn;

    private static PawnTypeId[] Fill(PawnTypeId[]? pawns) =>
        [.. (pawns ?? []).Concat(DefaultPawns).Distinct().Take(Board.PawnsPerPlayer)];
}

internal static class Catalog
{
    public static PawnDefinition Pawn(PawnTypeId type) =>
        type == PawnTypes.Wolf ? Create(type, Abilities.Scent, AbilityKind.Passive, null)
        : type == PawnTypes.Jester ? Create(type, Abilities.FoolsImmunity, AbilityKind.Passive, null)
        : type == PawnTypes.Wizard ? Create(type, Abilities.Teleport, AbilityKind.ActiveTurn, 2)
        : type == PawnTypes.Poisoner ? Create(type, Abilities.ToxicShot, AbilityKind.Active, 1)
        : type == PawnTypes.Trapper ? Create(type, Abilities.PlaceTrap, AbilityKind.Active, 3)
        : type == PawnTypes.Assassin ? Create(type, Abilities.Backstab, AbilityKind.Active, 1)
        : type == PawnTypes.Inferno ? Create(type, Abilities.EternalFlame, AbilityKind.Passive, null)
        : type == PawnTypes.SoulCollector ? Create(type, Abilities.SoulHarvest, AbilityKind.Passive, null)
        : type == PawnTypes.Chivalry ? Create(type, Abilities.Charge, AbilityKind.ActiveTurn, 1)
        : type == PawnTypes.Famine ? Create(type, Abilities.Starvation, AbilityKind.Passive, null)
        : Create(type, Abilities.CallOfTheSea, AbilityKind.Passive, null);

    public static CommanderDefinition Oracle { get; } = new(Commanders.Oracle, "", "", 1);

    public static MatchLoadout Loadout(params IEnumerable<PawnTypeId> pawns) => new([.. pawns.Select(Pawn)], Oracle);

    private static PawnDefinition Create(PawnTypeId type, AbilityId ability, AbilityKind kind, int? uses) =>
        new(type, "", new AbilityDefinition(ability, "", "", kind, uses));
}
