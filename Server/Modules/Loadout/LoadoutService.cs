using Runepawn.Contracts.Common;
using Runepawn.Contracts.Loadout;
using Runepawn.Contracts.Server;

namespace Runepawn.Server.Loadout;

internal sealed class LoadoutService(Catalog catalog, LoadoutDatabase database)
    : ILoadoutService, IServerEventHandler<PlayerRegistered>
{
    public Task HandleAsync(PlayerRegistered serverEvent, CancellationToken cancellationToken) =>
        database.GrantAsync(serverEvent.Player, catalog.Starter, cancellationToken);

    public Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new CatalogResponse(catalog.Pawns, catalog.Commanders, catalog.Sets));

    public async Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        var owned = Owned(await GetRecordAsync(player, cancellationToken));
        return Result<CollectionResponse>.Ok(new CollectionResponse(owned.Pawns, owned.Commanders));
    }

    public async Task GrantAsync(
        PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken = default)
    {
        // Checked first, because an unknown item would be stored and paid for, but never shown.
        var known = catalog.OwnedItems(pawns, commanders);
        if (known.Pawns.Count != pawns.Distinct().Count() || known.Commanders.Count != commanders.Distinct().Count())
            throw new ArgumentException("An item is not in the catalog.");

        await GetRecordAsync(player, cancellationToken);
        await database.AddAsync(player, pawns, commanders, cancellationToken);
    }

    public async Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        var record = await GetRecordAsync(player, cancellationToken);
        return Result<LoadoutResponse>.Ok(ResponseOf(record));
    }

    public async Task<Result<LoadoutResponse>> SaveLoadoutAsync(
        PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken = default)
    {
        var record = await GetRecordAsync(player, cancellationToken);
        var number = request.Number ?? record.Active;
        if (number is < 1 or > PlayerLoadout.SavedCount)
            return Result<LoadoutResponse>.Fail(ErrorCode.InvalidRequest, $"There is no loadout {number}.");
        if (LoadoutRules.Validate(request.Loadout, Owned(record)) is { } error)
            return Result<LoadoutResponse>.Fail(error.Code, error.Detail);

        await database.SaveAsync(player, number, request.Loadout, cancellationToken);
        var loadouts = record.Loadouts.ToArray();
        loadouts[number - 1] = request.Loadout;
        return Result<LoadoutResponse>.Ok(ResponseOf(record with { Loadouts = loadouts, Active = number }));
    }

    public async Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default)
    {
        var record = await GetRecordAsync(player, cancellationToken);
        // It may be incomplete, and it can stop being valid when an item leaves the catalog.
        if (LoadoutRules.ValidateForMatch(record.Loadout, Owned(record)) is { } error)
            return Result<MatchLoadout>.Fail(ErrorCode.LoadoutIncomplete, $"The saved loadout cannot play: {error.Code}.");

        return Result<MatchLoadout>.Ok(new MatchLoadout(
            [.. record.Loadout.Pawns.Select(id => catalog.Pawns.Single(p => p.Id == id))],
            catalog.Commanders.Single(c => c.Id == record.Loadout.Commander)));
    }

    public MatchLoadout CreateBotLoadout() => new(
        [.. catalog.Pawns.OrderBy(_ => Random.Shared.Next()).Take(PlayerLoadout.PawnCount)],
        catalog.Commanders[Random.Shared.Next(catalog.Commanders.Count)]);

    /// <summary>
    /// The event bus does not repeat a failed handler, so a player whose <see cref="PlayerRegistered"/> was lost
    /// receives the starter content here.
    /// </summary>
    private async Task<PlayerRecord> GetRecordAsync(PlayerId player, CancellationToken cancellationToken)
    {
        if (await database.FindAsync(player, cancellationToken) is { } record) return record;

        await database.GrantAsync(player, catalog.Starter, cancellationToken);
        return await database.FindAsync(player, cancellationToken)
            ?? throw new InvalidOperationException($"Player {player} has no loadout after the grant.");
    }

    private static LoadoutResponse ResponseOf(PlayerRecord record) => new(record.Loadout, record.Active, record.Loadouts);

    private OwnedItems Owned(PlayerRecord record) => catalog.OwnedItems(record.Pawns, record.Commanders);
}
