using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Json;

namespace Runepawn.Server.Economy;

/// <param name="Pawns">A pawn without a price is not sold.</param>
internal sealed record Prices(IReadOnlyDictionary<string, Price> Pawns, IReadOnlyDictionary<string, Price> Commanders);

/// <param name="CheaperPawnPercent">How much the pawns of the day are cheaper, in Crowns only.</param>
/// <param name="WholeSetPercent">How much the missing pawns of a set are cheaper together.</param>
/// <param name="CompleteSetRunes">Once for every set with all its pawns.</param>
internal sealed record ShopBalance(
    int GiftCrowns, int CheaperPawnsPerDay, int CheaperPawnPercent, int WholeSetPercent, int CompleteSetRunes);

/// <param name="RewardedPerDay">Further matches against bots on the same day give nothing.</param>
internal sealed record BotMatchBalance(int WinCrowns, int OtherCrowns, int WinPoints, int OtherPoints, int RewardedPerDay);

/// <param name="CrownsByPlace">From the first place to the last, for each number of players.</param>
/// <param name="PointsByPlace">Points for the level, in the same way.</param>
internal sealed record MatchBalance(
    IReadOnlyDictionary<int, IReadOnlyList<int>> CrownsByPlace, IReadOnlyDictionary<int, IReadOnlyList<int>> PointsByPlace,
    int FirstWinCrowns, BotMatchBalance AgainstBots);

/// <param name="Crowns">For reaching a level, unless <paramref name="CrownsForLevel"/> has another number for it.</param>
internal sealed record LevelBalance(
    int FirstLevelPoints, int MorePointsPerLevel, int Crowns, int Runes, IReadOnlyDictionary<int, int> CrownsForLevel)
{
    /// <summary>Points that a level takes before the next one.</summary>
    public int PointsNeeded(int level) => FirstLevelPoints + (level - 1) * MorePointsPerLevel;
}

/// <summary>All numbers of the economy, read from <c>Shared/Balance/economy.json</c>.</summary>
internal sealed record EconomyBalance(Wallet NewPlayer, Prices Prices, ShopBalance Shop, MatchBalance Matches, LevelBalance Levels)
{
    public const string FileName = "economy.json";

    public static EconomyBalance Load()
    {
        using var stream = typeof(EconomyBalance).Assembly.GetManifestResourceStream(FileName)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Throws on a mistake, so that it stops the server at the start and not a purchase.</summary>
    public static EconomyBalance Parse(string json)
    {
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        ContractsJson.Configure(options);
        EconomyBalance balance;
        try
        {
            balance = JsonSerializer.Deserialize<EconomyBalance>(json, options) ?? throw Invalid("it is empty");
        }
        catch (JsonException exception)
        {
            throw Invalid(exception.Message);
        }

        if (balance.Prices.Pawns.Values.Concat(balance.Prices.Commanders.Values).Any(price => price.Crowns <= 0 || price.Runes <= 0))
            throw Invalid("every price must be above zero");

        var (shop, matches, levels) = (balance.Shop, balance.Matches, balance.Levels);
        if (new[] { shop.CheaperPawnPercent, shop.WholeSetPercent }.Any(percent => percent is < 0 or >= 100))
            throw Invalid("a discount must be from 0 to 99 percent");
        if (matches.CrownsByPlace.Concat(matches.PointsByPlace).Any(entry => entry.Value.Count != entry.Key))
            throw Invalid("crownsByPlace and pointsByPlace need one number for every place");
        if (!matches.CrownsByPlace.Keys.ToHashSet().SetEquals(matches.PointsByPlace.Keys))
            throw Invalid("crownsByPlace and pointsByPlace need the same numbers of players");
        if (levels.FirstLevelPoints <= 0 || levels.MorePointsPerLevel < 0) throw Invalid("a level must take points");

        int[] amounts =
        [
            balance.NewPlayer.Crowns, balance.NewPlayer.Runes, shop.GiftCrowns, shop.CheaperPawnsPerDay, shop.CompleteSetRunes,
            .. matches.CrownsByPlace.Values.SelectMany(crowns => crowns), .. matches.PointsByPlace.Values.SelectMany(points => points), matches.FirstWinCrowns,
            matches.AgainstBots.WinCrowns, matches.AgainstBots.OtherCrowns, matches.AgainstBots.WinPoints, matches.AgainstBots.OtherPoints,
            matches.AgainstBots.RewardedPerDay, levels.Crowns, levels.Runes, .. levels.CrownsForLevel.Values,
        ];
        if (amounts.Any(amount => amount < 0)) throw Invalid("a number is below zero");
        return balance;
    }

    /// <returns><c>null</c> when it is not sold.</returns>
    public Price? PriceOf(PawnTypeId pawn) => Prices.Pawns.GetValueOrDefault(pawn.Value);

    /// <inheritdoc cref="PriceOf(PawnTypeId)"/>
    public Price? PriceOf(CommanderId commander) => Prices.Commanders.GetValueOrDefault(commander.Value);

    public static int Cheaper(int price, int percent) => price - price * percent / 100;

    private static InvalidDataException Invalid(string reason) => new($"{FileName} is invalid: {reason}.");
}
