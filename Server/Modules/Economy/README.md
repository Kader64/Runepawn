# Economy

What a player has (Crowns, Runes, level), what the shop sells to them, and what a finished match pays. The look of the shop is not here.

## Contracts used

| Implements | Handles | Calls | Sends | Publishes |
| --- | --- | --- | --- | --- |
| `IEconomyService` | `MatchCompleted` | `ILoadoutService`, `IPlayerNotifier`, `IServerEventBus` | `MatchRewarded` | `MatchPaid` |

## Balance

All prices and rewards are in [`Shared/Balance/economy.json`](../../../Shared/Balance/README.md#shop-and-rewards), the sets in `characters.json`. The server does not start when a number in the file makes no sense.

## Behavior

- **Account:** made on the first request or match of a player.
- **Offers:** only what the player does not own and what has a price. Each price is in Crowns and in Runes, and the player chooses one of them.
- **Day:** ends at midnight UTC. It brings new cheaper pawns, a new gift and a new first win. The cheaper pawns are drawn for each player and saved, so buying one does not bring another. They are cheaper only in Crowns.
- **Sets:** the missing pawns of a set are offered together for fewer Runes when at least two are missing and all of them are for sale. A complete set of 4 pays its Runes once, the next time the player opens the shop.
- **Price seen by the player:** a purchase carries it. When the price has changed, nothing is bought and the error is `PriceChanged`.
- **Matches:** a player who forfeited gets nothing, and neither does anyone after an aborted match. Against bots and with friends only the first matches of a day pay, both kinds together, and they pay the same. A match is paid for once, also when its event comes again.
- **Levels:** they pay when they are reached, several in one match if needed.

| A purchase | Error |
| --- | --- |
| of something without an offer | `NotForSale` |
| of an owned item | `AlreadyOwned` |
| for another price than the current one | `PriceChanged` |
| for more than the player has | `NotEnoughCurrency` |

A second gift on one day returns `GiftAlreadyTaken`.

## Payment and delivery

The payment is in this module and the owned items are in Loadout, so there is no common transaction. A purchase is first paid for and saved as not delivered, then given with `ILoadoutService.GrantAsync`, which can be repeated safely, and then marked. When the server stops in between, the next request of the player finishes the delivery. Every change of an account locks its row, so two requests at once cannot spend the same Crowns.

## Database

Schema `economy`, created at the start: `accounts`, `purchases`, `payments`, `complete_sets`, `match_rewards`. It has no foreign keys to other modules.

## Tests

```
dotnet test Tests/Economy.Tests
```

They need PostgreSQL. They start it in Docker, or use the server from `RUNEPAWN_TEST_POSTGRES`.
