using Runepawn.Contracts.Client;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>The MVP catalog with everything unlocked, kept in memory. Also used by <c>Tests/Client.Tests</c>.</summary>
internal sealed class FakeLoadoutClient : ILoadoutClient
{
    public static readonly PlayerLoadout Default =
        new([PawnTypes.Wolf, PawnTypes.Jester, PawnTypes.Wizard, PawnTypes.Poisoner], Commanders.Oracle);

    /// <summary>When set, every call fails with this code.</summary>
    public ErrorCode? Failure { get; set; }

    /// <summary>When set, a save waits for this task.</summary>
    public Task? SaveGate { get; set; }

    /// <summary>Added to the catalog after the MVP pawns, to test a longer list.</summary>
    public List<PawnDefinition> MorePawns { get; } = [];
    public List<CommanderDefinition> MoreCommanders { get; } = [];
    public List<PawnSetDefinition> Sets { get; } = [];

    public List<PawnTypeId> OwnedPawns { get; } = [.. PawnTypes.Mvp];
    public List<CommanderId> OwnedCommanders { get; } = [.. Commanders.Mvp];
    public PlayerLoadout Stored { get; set; } = Default;
    public List<PlayerLoadout> SaveRequests { get; } = [];

    public Task<Result<CatalogResponse>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        Reply(new CatalogResponse(
            [
                Pawn(PawnTypes.Wolf, Abilities.Scent, AbilityKind.Passive, null),
                Pawn(PawnTypes.Jester, Abilities.FoolsImmunity, AbilityKind.Passive, null),
                Pawn(PawnTypes.Wizard, Abilities.Teleport, AbilityKind.ActiveTurn, 2),
                Pawn(PawnTypes.Poisoner, Abilities.ToxicShot, AbilityKind.Active, 1),
                Pawn(PawnTypes.Trapper, Abilities.PlaceTrap, AbilityKind.Active, 3),
                Pawn(PawnTypes.Assassin, Abilities.Backstab, AbilityKind.Active, 1),
                .. MorePawns,
            ],
            [new CommanderDefinition(Commanders.Oracle, "commander.oracle.name", "commander.oracle.description", 1), .. MoreCommanders],
            Sets));

    public Task<Result<CollectionResponse>> GetCollectionAsync(CancellationToken cancellationToken = default) =>
        Reply(new CollectionResponse(OwnedPawns, OwnedCommanders));

    public Task<Result<LoadoutResponse>> GetLoadoutAsync(CancellationToken cancellationToken = default) =>
        Reply(new LoadoutResponse(Stored));

    public async Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerLoadout loadout, CancellationToken cancellationToken = default)
    {
        SaveRequests.Add(loadout);
        if (SaveGate is { } gate) await gate;
        if (Failure is null) Stored = loadout;
        return await Reply(new LoadoutResponse(loadout));
    }

    private Task<Result<T>> Reply<T>(T value) where T : class =>
        Task.FromResult(Failure is { } code ? Result<T>.Fail(code) : Result<T>.Ok(value));

    public static PawnDefinition Pawn(PawnTypeId id, AbilityId ability, AbilityKind kind, int? uses, int? cooldown = null) =>
        new(id, $"pawn.{id}.name",
            new AbilityDefinition(ability, $"ability.{ability}.name", $"ability.{ability}.description", kind, uses, cooldown));
}
