using System.Text.Json;
using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Match;
using Runepawn.Contracts.Matchmaking;

namespace Runepawn.Client.Tests.MatchView;

/// <summary>Stands in for Network. Remembers calls and answers with what the test has set.</summary>
internal sealed class FakeMatchServer : IMatchClient, ILoadoutClient, IMatchmakingClient
{
    /// <summary>The penalty for leaving that the player still has.</summary>
    public int BlockedForMs { get; set; }

    public Task<Result<LeavePenaltyResponse>> GetLeavePenaltyAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result<LeavePenaltyResponse>.Ok(new(BlockedForMs, 0)));
    public Task<Result> JoinQueueAsync(GameMode mode, int bots = 0, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result> LeaveQueueAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public Result<ActiveMatchResponse> Active { get; set; } = Result<ActiveMatchResponse>.Ok(new ActiveMatchResponse(null));
    public Result JoinResult { get; set; } = Result.Ok;
    public Func<Task<Result>> SubmitResult { get; set; } = () => Task.FromResult(Result.Ok);

    public Result LeaveResult { get; set; } = Result.Ok;

    public int Joins { get; private set; }
    public int Leaves { get; private set; }
    public int Confirmations { get; private set; }
    public List<(long Number, GameAction Action)> Submitted { get; } = [];

    /// <summary>Called when the client joins, e.g. to publish a snapshot.</summary>
    public Action? OnJoin { get; set; }
    /// <summary>Called when the client leaves, before the reply.</summary>
    public Action? OnLeave { get; set; }

    public Task<Result<ActiveMatchResponse>> GetActiveMatchAsync(CancellationToken cancellationToken = default) => Task.FromResult(Active);

    public Task<Result> JoinMatchAsync(MatchId match, CancellationToken cancellationToken = default)
    {
        Joins++;
        OnJoin?.Invoke();
        return Task.FromResult(JoinResult);
    }

    public Task<Result> SubmitActionAsync(MatchId match, long actionNumber, GameAction action, CancellationToken cancellationToken = default)
    {
        Submitted.Add((actionNumber, action));
        return SubmitResult();
    }

    public Task<Result> ConfirmPresenceAsync(MatchId match, CancellationToken cancellationToken = default)
    {
        Confirmations++;
        return Task.FromResult(Result.Ok);
    }

    public Task<Result> LeaveMatchAsync(MatchId match, CancellationToken cancellationToken = default)
    {
        Leaves++;
        OnLeave?.Invoke();
        return Task.FromResult(LeaveResult);
    }

    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result<CatalogResponse>.Ok(Catalog));

    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, int? number = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    public static CatalogResponse Catalog { get; } = new(
        [
            Pawn(PawnTypes.Wolf, Abilities.Scent, AbilityKind.Passive, null),
            Pawn(PawnTypes.Jester, Abilities.FoolsImmunity, AbilityKind.Passive, null),
            Pawn(PawnTypes.Wizard, Abilities.Teleport, AbilityKind.ActiveTurn, 2),
            Pawn(PawnTypes.Poisoner, Abilities.ToxicShot, AbilityKind.Active, 1),
            Pawn(PawnTypes.Trapper, Abilities.PlaceTrap, AbilityKind.Active, 3),
            Pawn(PawnTypes.Assassin, Abilities.Backstab, AbilityKind.Active, 1),
            Pawn(PawnTypes.Inferno, Abilities.EternalFlame, AbilityKind.Passive, null),
            Pawn(PawnTypes.SoulCollector, Abilities.SoulHarvest, AbilityKind.Passive, null),
            Pawn(PawnTypes.Chivalry, Abilities.Charge, AbilityKind.ActiveTurn, 1),
            Pawn(PawnTypes.Famine, Abilities.Starvation, AbilityKind.Passive, null),
            Pawn(PawnTypes.Siren, Abilities.CallOfTheSea, AbilityKind.Passive, null),
            Pawn(PawnTypes.Berserker, Abilities.Rage, AbilityKind.Active, 1),
            Pawn(PawnTypes.Snowman, Abilities.Snowball, AbilityKind.Active, null, cooldown: 3),
            Pawn(PawnTypes.Phoenix, Abilities.Rebirth, AbilityKind.Passive, null),
            Pawn(PawnTypes.Alchemist, Abilities.Brew, AbilityKind.Active, null, cooldown: 3),
            Pawn(PawnTypes.Shaman, Abilities.AncestralSpirits, AbilityKind.Passive, null),
            Pawn(PawnTypes.Chronomancer, Abilities.TurnBackTime, AbilityKind.Active, 1),
            Pawn(PawnTypes.Runemage, Abilities.RuneOfProtection, AbilityKind.Active, 2),
        ],
        [
            new CommanderDefinition(Commanders.Oracle, "commander.oracle.name", "commander.oracle.description", null, CooldownTurns: 3),
            new CommanderDefinition(Commanders.Herald, "commander.herald.name", "commander.herald.description", null),
        ],
        ReadSets());

    /// <summary>The real sets, because a card gets its color from the set of the pawn.</summary>
    private static List<PawnSetDefinition> ReadSets()
    {
        using var stream = typeof(FakeMatchServer).Assembly.GetManifestResourceStream("characters.json")!;
        using var characters = JsonDocument.Parse(stream);
        return [.. characters.RootElement.GetProperty("sets").EnumerateArray().Select(set => new PawnSetDefinition(
            new PawnSetId(set.GetProperty("id").GetString()!), "", set.GetProperty("color").GetString()!,
            [.. set.GetProperty("pawns").EnumerateArray().Select(pawn => new PawnTypeId(pawn.GetString()!))], []))];
    }

    private static PawnDefinition Pawn(PawnTypeId pawn, AbilityId ability, AbilityKind kind, int? uses, int? cooldown = null) => new(pawn, $"pawn.{pawn}.name",
        new AbilityDefinition(ability, $"ability.{ability}.name", $"ability.{ability}.description", kind, uses, cooldown));
}
