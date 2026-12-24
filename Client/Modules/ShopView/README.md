# ShopView

The shop: today's offers and gift, the sets of pawns and the commanders, on the inside wall of a tower. It is the first tab of the main menu.

## Contracts

| Contract | How ShopView uses it |
| --- | --- |
| `IScreen` | Implements, in `ShopScreen` |
| `IBackButtonHandler` | Implements: closes the page with new pawns or the purchase window. The menu passes the press on to a tab |
| `IEconomyClient` | Reads the shop, buys pawns, commanders and sets, takes the gift |
| `ILoadoutClient` | Reads the catalog once and the collection with every reading of the shop |
| `TabRequested` | Publishes, to open the loadout after a purchase |
| `ILocalizer` | Texts with numbers |
| `AssetFolders`, `CardNames`, `UiNames`, `ThemeVariations` | The wall, windows, cards, icons and the looks of all plates and buttons |
| `SoundNames`, `AudioBuses` | Click of every button. The cards of characters are silent |

## Behaviour

- **The server decides:** the shop shows the prices it was given and sends the price with the purchase. When the server refuses, for example because the price changed at midnight, the shop is read again and the window says why.
- **Two touches to buy:** a card opens a window with the character and its ability. The two buttons with prices are the confirmation. A price that is too high is grey. A touch of it makes the button shake and points at the balance, and the window says how much is missing.
- **One request at a time:** nothing can be bought while a purchase or the gift is on its way.
- **Fresh data:** everything is read again each time the tab opens and when the day ends. After a failure the last known shop stays.
- **Sets:** a set always has four places. Pawns that come later are dark, with a name when it was announced. The button for the whole set appears when the server offers it.
- **End of the list:** there is no floor. The finger can pull the list a little beyond either end, and it springs back (`SpringScroll`). The wall goes on behind it.

## Structure

| File | Contents |
| --- | --- |
| `ShopState` | Everything the shop knows and does, without Godot types |
| `ShopScreen` | The list and the strip with balances |
| `SetWindow`, `NewItems` | The window that sells a whole set and the page after a purchase, both over the whole screen |
| `ShopPage`, `Wall` | The page of the list and the wall behind it |

The window of a character, cards, plates, buttons and the list are shared components from [`Client/Ui`](../../Ui/README.md).

The distances are in [`Docs/ui-style.md`](../../../Docs/ui-style.md).

## Trying it without a server

```
godot --path Client res://Tests/ShopView/preview.tscn -- locale=pl
godot --path Client res://Tests/ShopView/preview.tscn -- locale=pl shots=/tmp/shop
```

The second command saves pictures of the main states and quits.

## Tests

`Tests/Client.Tests/ShopView` covers `ShopState`: owned and coming pawns, prices, refusals, the gift and the time left. `Client/Tests/ShopView` runs the real screen in the engine. Both use `FakeShop` in place of the server.
