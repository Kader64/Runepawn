using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Loadout;

/// <summary>How an ability is activated.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AbilityKind>))]
public enum AbilityKind
{
    /// <summary>PASSIVE: works on its own.</summary>
    Passive,
    /// <summary>ACTIVE: does not use the turn, can be used before the roll and after the move.</summary>
    Active,
    /// <summary>ACTIVE_TURN: only before the roll, ends the turn.</summary>
    ActiveTurn,
    /// <summary>HOME: works on its own, but only when the pawn enters home or stands there. No other kind works in home.</summary>
    Home,
}

/// <param name="NameKey">PL/EN text key, translated by the client.</param>
/// <param name="Uses">Uses per life: they come back when the pawn is captured. <c>null</c> means unlimited.</param>
/// <param name="CooldownTurns">
/// The ability can be used again this many of the owner's turns later. The key is the number of players in the match, from
/// <c>Board.MinPlayers</c> to <c>Board.MaxPlayers</c>. A capture of the pawn ends the cooldown. <c>null</c> means no cooldown.
/// </param>
public sealed record AbilityDefinition(
    AbilityId Id, string NameKey, string DescriptionKey, AbilityKind Kind, int? Uses,
    IReadOnlyDictionary<int, int>? CooldownTurns = null);

public sealed record PawnDefinition(PawnTypeId Id, string NameKey, AbilityDefinition Ability);

/// <param name="Uses">Uses per match, <c>null</c> means unlimited.</param>
/// <param name="CooldownTurns">As in <see cref="AbilityDefinition"/>, but the same for every number of players.</param>
public sealed record CommanderDefinition(
    CommanderId Id, string NameKey, string DescriptionKey, int? Uses, int? CooldownTurns = null);

/// <summary>A themed set of pawns. It has no effect in a match.</summary>
/// <param name="Color">Color of the set in the interface, as <c>#rrggbb</c>.</param>
/// <param name="Pawns">At most <see cref="Size"/>. A pawn belongs to one set at most.</param>
/// <param name="ComingNameKeys">Names of pawns that will join later. The other missing places have no name yet.</param>
public sealed record PawnSetDefinition(
    PawnSetId Id, string NameKey, string Color, IReadOnlyList<PawnTypeId> Pawns, IReadOnlyList<string> ComingNameKeys)
{
    public const int Size = 4;
}

/// <summary>
/// Loadout saved by the player: up to <see cref="PawnCount"/> different pawns and a commander. An incomplete one is kept, but it cannot play.
/// </summary>
/// <param name="Pawns">The order determines <c>PawnRef.Slot</c> in the match.</param>
/// <param name="Commander"><c>null</c> when none is chosen.</param>
public sealed record PlayerLoadout(IReadOnlyList<PawnTypeId> Pawns, CommanderId? Commander)
{
    /// <summary>How many pawns a match needs.</summary>
    public const int PawnCount = 4;

    /// <summary>How many loadouts every player has. They are numbered from 1.</summary>
    public const int SavedCount = 3;
}

/// <summary>Loadout with full definitions. GameSession passes it to GameRules, so that ability uses have a single source.</summary>
public sealed record MatchLoadout(IReadOnlyList<PawnDefinition> Pawns, CommanderDefinition Commander);

public sealed record CatalogResponse(
    IReadOnlyList<PawnDefinition> Pawns,
    IReadOnlyList<CommanderDefinition> Commanders,
    IReadOnlyList<PawnSetDefinition> Sets) : Message;

/// <summary>Items owned by the player.</summary>
public sealed record CollectionResponse(
    IReadOnlyList<PawnTypeId> Pawns,
    IReadOnlyList<CommanderId> Commanders) : Message;

/// <param name="Loadout">The active one, which plays in the next match.</param>
/// <param name="Number">Number of the active one.</param>
/// <param name="All">All loadouts in the order of their numbers. <c>null</c> from a server that keeps only one.</param>
public sealed record LoadoutResponse(PlayerLoadout Loadout, int Number = 1, IReadOnlyList<PlayerLoadout>? All = null) : Message;

/// <param name="Number">The loadout to replace, which also becomes the active one. <c>null</c> replaces the active one.</param>
public sealed record SaveLoadoutRequest(PlayerLoadout Loadout, int? Number = null) : Message;

/// <summary>Implemented by Loadout. Called by Host, <see cref="GetMatchLoadoutAsync"/> also by Matchmaking and GameSession, and the catalog, the collection and <see cref="GrantAsync"/> by Economy.</summary>
public interface ILoadoutService
{
    Task<CatalogResponse> GetCatalogAsync(CancellationToken cancellationToken = default);
    Task<Result<CollectionResponse>> GetCollectionAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result<LoadoutResponse>> GetLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default);

    /// <summary>Also keeps an incomplete loadout, with which the player cannot start a match.</summary>
    Task<Result<LoadoutResponse>> SaveLoadoutAsync(PlayerId player, SaveLoadoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives the player items for good. Items that they already own are skipped, so a repeat is safe.</summary>
    Task GrantAsync(
        PlayerId player, IReadOnlyList<PawnTypeId> pawns, IReadOnlyList<CommanderId> commanders, CancellationToken cancellationToken = default);

    /// <summary>Returns a loadout ready to play or <see cref="ErrorCode.LoadoutIncomplete"/>.</summary>
    Task<Result<MatchLoadout>> GetMatchLoadoutAsync(PlayerId player, CancellationToken cancellationToken = default);

    /// <summary>A random valid loadout from the whole catalog, for a seat that belongs to a bot.</summary>
    MatchLoadout CreateBotLoadout();
}
