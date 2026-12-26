using System.Text.Json.Serialization;
using Runepawn.Contracts.Common;

namespace Runepawn.Contracts.Economy;

[JsonConverter(typeof(JsonStringEnumConverter<Currency>))]
public enum Currency
{
    /// <summary>The normal currency, earned in every match.</summary>
    Crowns,
    /// <summary>The premium currency.</summary>
    Runes,
}

/// <summary>What a player has.</summary>
public sealed record Wallet(int Crowns, int Runes);

/// <summary>The player pays one of the two, not both.</summary>
public sealed record Price(int Crowns, int Runes);

/// <param name="Level">From 1.</param>
/// <param name="Points">Points gathered on this level.</param>
/// <param name="PointsNeeded">Points that this level takes in all.</param>
public sealed record PlayerLevel(int Level, int Points, int PointsNeeded);

/// <param name="Price">What the player pays now.</param>
/// <param name="RegularCrowns">The usual price in Crowns when the pawn is cheaper today, otherwise <c>null</c>.</param>
public sealed record PawnOffer(PawnTypeId Pawn, Price Price, int? RegularCrowns = null);

public sealed record CommanderOffer(CommanderId Commander, Price Price);

/// <summary>All pawns of a set that the player is missing, together and cheaper. Offered only when at least two are missing.</summary>
/// <param name="Runes">Price of all of them.</param>
/// <param name="RegularRunes">What they cost one by one.</param>
public sealed record SetOffer(PawnSetId Set, IReadOnlyList<PawnTypeId> Pawns, int Runes, int RegularRunes);

/// <summary>The shop of one player. It has only what they do not own yet.</summary>
/// <param name="Today">Pawns that are cheaper today, in the order to show them. They are also in <paramref name="Pawns"/>.</param>
/// <param name="GiftCrowns">Today's gift, or <c>null</c> when the player has already taken it.</param>
/// <param name="DayEndsInMs">Time until new offers and a new gift, at the moment of sending. Does not depend on the phone's clock.</param>
public sealed record ShopResponse(
    Wallet Wallet,
    PlayerLevel Level,
    IReadOnlyList<PawnOffer> Pawns,
    IReadOnlyList<CommanderOffer> Commanders,
    IReadOnlyList<SetOffer> Sets,
    IReadOnlyList<PawnTypeId> Today,
    int? GiftCrowns,
    int DayEndsInMs) : Message;

/// <summary>For the screens that show only the balance and the level.</summary>
public sealed record WalletResponse(Wallet Wallet, PlayerLevel Level) : Message;

/// <param name="Amount">The price the player saw. Another one gives <see cref="ErrorCode.PriceChanged"/> and nothing is bought.</param>
public sealed record BuyPawnRequest(PawnTypeId Pawn, Currency Currency, int Amount) : Message;

/// <param name="Amount">As in <see cref="BuyPawnRequest"/>.</param>
public sealed record BuyCommanderRequest(CommanderId Commander, Currency Currency, int Amount) : Message;

/// <param name="Runes">As the amount in <see cref="BuyPawnRequest"/>.</param>
public sealed record BuySetRequest(PawnSetId Set, int Runes) : Message;

/// <summary>Takes today's gift.</summary>
public sealed record TakeGiftRequest : Message;

[JsonConverter(typeof(JsonStringEnumConverter<RewardReason>))]
public enum RewardReason
{
    /// <summary>For the place in the match.</summary>
    Match,
    /// <summary>The first win of the day against other players, but not friends from a room.</summary>
    FirstWin,
    LevelUp,
}

/// <summary>One line of the list of rewards.</summary>
public sealed record Reward(RewardReason Reason, int Crowns, int Runes);

/// <summary>
/// Sent by Economy after a match that was not aborted, shortly after <c>MatchEnded</c>. A player who left before
/// bringing their pawns home gets nothing and no message.
/// </summary>
/// <param name="Rewards">Empty when the player has used up today's rewards for matches against bots and with friends, which are counted together.</param>
/// <param name="Points">Points for the level that the match gave.</param>
/// <param name="Wallet">Already with the rewards.</param>
/// <param name="Level">Already with the points.</param>
public sealed record MatchRewarded(
    MatchId Match, IReadOnlyList<Reward> Rewards, int Points, Wallet Wallet, PlayerLevel Level) : ServerMessage;

/// <summary>Implemented by Economy, called by Host. Every purchase returns the shop as it is after it.</summary>
public interface IEconomyService
{
    Task<Result<WalletResponse>> GetWalletAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> GetShopAsync(PlayerId player, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> BuyPawnAsync(PlayerId player, BuyPawnRequest request, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> BuyCommanderAsync(PlayerId player, BuyCommanderRequest request, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> BuySetAsync(PlayerId player, BuySetRequest request, CancellationToken cancellationToken = default);
    Task<Result<ShopResponse>> TakeGiftAsync(PlayerId player, CancellationToken cancellationToken = default);
}
