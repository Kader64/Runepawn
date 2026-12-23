using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Loadout;

/// <summary>Sposób aktywacji umiejętności.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AbilityKind>))]
public enum AbilityKind
{
    /// <summary>PASSIVE: działa sama.</summary>
    Passive,
    /// <summary>ACTIVE: nie zużywa tury, można użyć przed rzutem i po ruchu.</summary>
    Active,
    /// <summary>ACTIVE_TURN: tylko przed rzutem, kończy turę.</summary>
    ActiveTurn,
}

/// <param name="NameKey">Klucz tekstu PL/EN, tłumaczy klient.</param>
/// <param name="Uses">Liczba użyć na mecz, <c>null</c> oznacza brak limitu.</param>
public sealed record AbilityDefinition(AbilityId Id, string NameKey, string DescriptionKey, AbilityKind Kind, int? Uses);

public sealed record PawnDefinition(PawnTypeId Id, string NameKey, AbilityDefinition Ability);

/// <param name="Uses">Liczba użyć na mecz, <c>null</c> oznacza brak limitu.</param>
public sealed record CommanderDefinition(CommanderId Id, string NameKey, string DescriptionKey, int? Uses);

/// <summary>Zestaw zapisany przez gracza: 4 różne pionki i dowódca.</summary>
/// <param name="Pawns">Kolejność wyznacza <c>PawnRef.Slot</c> w meczu.</param>
public sealed record PlayerLoadout(IReadOnlyList<PawnTypeId> Pawns, CommanderId Commander);

/// <summary>Zestaw z pełnymi definicjami. GameSession przekazuje go do GameRules, żeby liczby użyć miały jedno źródło.</summary>
public sealed record MatchLoadout(IReadOnlyList<PawnDefinition> Pawns, CommanderDefinition Commander);

public sealed record CatalogResponse(
    IReadOnlyList<PawnDefinition> Pawns,
    IReadOnlyList<CommanderDefinition> Commanders) : Message;

/// <summary>Elementy posiadane przez gracza.</summary>
public sealed record CollectionResponse(
    IReadOnlyList<PawnTypeId> Pawns,
    IReadOnlyList<CommanderId> Commanders) : Message;

public sealed record LoadoutResponse(PlayerLoadout Loadout) : Message;

public sealed record SaveLoadoutRequest(PlayerLoadout Loadout) : Message;

/// <summary>Implementuje Loadout. Woła Host, a <see cref="GetMatchLoadoutAsync"/> także Matchmaking i GameSession.</summary>
public interface ILoadoutService
{
    Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Zwraca zestaw gotowy do gry albo <see cref="ErrorCode.LoadoutIncomplete"/>.</summary>
    Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default);
}
