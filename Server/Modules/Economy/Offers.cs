using Runepawn.Contracts.Common;
using Runepawn.Contracts.Economy;
using Runepawn.Contracts.Loadout;

namespace Runepawn.Server.Economy;

/// <summary>What the shop sells to one player now, only items that they do not own.</summary>
internal sealed record Offers(
    IReadOnlyList<PawnOffer> Pawns, IReadOnlyList<CommanderOffer> Commanders, IReadOnlyList<SetOffer> Sets, IReadOnlyList<PawnTypeId> Today)
{
    /// <summary>Draws the pawns of the day if the player has none yet.</summary>
    public static Offers For(Account account, CatalogResponse catalog, CollectionResponse owned, EconomyBalance balance)
    {
        PawnTypeId[] forSale = [.. catalog.Pawns.Select(pawn => pawn.Id).Where(id => !owned.Pawns.Contains(id) && balance.PriceOf(id) is not null)];

        account.Today ??= [.. forSale.OrderBy(_ => Random.Shared.Next()).Take(balance.Shop.CheaperPawnsPerDay)];
        PawnTypeId[] today = [.. account.Today.Where(forSale.Contains)];

        return new Offers(
            [.. forSale.Select(id => Offer(id, balance.PriceOf(id)!))],
            [.. catalog.Commanders.Where(commander => !owned.Commanders.Contains(commander.Id))
                .Select(commander => (commander.Id, Price: balance.PriceOf(commander.Id)))
                .Where(commander => commander.Price is not null)
                .Select(commander => new CommanderOffer(commander.Id, commander.Price!))],
            [.. catalog.Sets.Select(OfferSet).OfType<SetOffer>()],
            today);

        PawnOffer Offer(PawnTypeId pawn, Price price) => today.Contains(pawn)
            ? new PawnOffer(pawn, price with { Crowns = EconomyBalance.Cheaper(price.Crowns, balance.Shop.CheaperPawnPercent) }, price.Crowns)
            : new PawnOffer(pawn, price);

        SetOffer? OfferSet(PawnSetDefinition set)
        {
            PawnTypeId[] missing = [.. set.Pawns.Where(pawn => !owned.Pawns.Contains(pawn))];
            // A single pawn has its own offer. A pawn that is not sold cannot come with a set either.
            if (missing.Length < 2 || !missing.All(forSale.Contains)) return null;
            var regular = missing.Sum(pawn => balance.PriceOf(pawn)!.Runes);
            return new SetOffer(set.Id, missing, EconomyBalance.Cheaper(regular, balance.Shop.WholeSetPercent), regular);
        }
    }
}
