# LoadoutView

The screen where the player browses pawns and commanders and builds up to three loadouts. It works as a whole screen (`ScreenId.Loadout`) and as a tab of the main menu. In a tab it has no bar with a title and a Menu button, and its list goes on under the camera.

## Contracts

| Contract | How LoadoutView uses it |
| --- | --- |
| `IScreen` | Implements, in `LoadoutScreen` |
| `IBackButtonHandler` | Implements: closes the page with a new character, then the details, then cancels a swap. The menu has to pass the press on to a tab |
| `ILoadoutClient` | Reads the catalog, collection and loadout once, when the screen opens. Saves the loadouts |
| `IEconomyClient` | Reads the balance and the prices of missing pawns and commanders, and buys them. Without an answer the screen works and shows no prices |
| `IClientEventBus`, `LoadoutSaved` | Publishes the open loadout after every save, so that Menu knows whether a match can start |
| `IScreenNavigator` | Returns to `Home`. `Current` tells whether the screen is a tab |
| `ILocalizer` | Texts with numbers |
| `AssetFolders`, `UiNames` | Interface graphics and the drawn cards of the characters |
| `ThemeVariations` | Looks of all buttons, panels and labels |
| `SoundNames`, `AudioBuses` | Click of every button, also in a tab. The cards of characters are silent |

## Behaviour

- **Case:** the open loadout is a band over the whole width with four places for the cards of pawns and, below them, a bar with the commander. It scrolls together with the collection. The status stands on that bar: what is missing under the name, and a swap or a failed save in place of the name.
- **Tabs:** one for each loadout. The open one plays in the next match. A server that sends a single loadout gives no tabs.
- **Saving:** there is no Save button. Every change is saved at once, also when it leaves the loadout incomplete, which blocks the start of a match. A gap keeps its place while the screen is open. The server keeps only the order of the pawns, so after the next launch the gaps are at the end. After an error the choice stays on the screen and a touch of the status line repeats the save.
- **One request at a time:** changes made during a save are sent after it, only the newest state of each loadout, and the open one last. A save that is running when the screen closes still finishes.
- **Swapping:** with a full loadout, the player picks a pawn and then points at the place it should take. A touch of the status line or the back button cancels. A pawn already in the loadout trades places, so there are no duplicates.
- **Removing:** the window of a pawn or the commander of the loadout has a Remove button. A touch of the empty place scrolls to the list.
- **Not owned:** such pawns and commanders are darkened. One that is for sale shows its price in Crowns, and its window sells it. After the purchase the same page as in the shop shows what is new (`NewItems`). When it closes, the window comes back and offers to use the character. When something is missing, the collection and prices are read again each time the tab appears, so a bought pawn is there at once.
- **Cards:** every character is a drawn card from `AssetFolders.Cards`: the mountains and the frame of its set, and the character between them. A character without a drawing shows an empty card, and one without a set gets the frame of the Heralds of Doom.
- **Filters:** by what limits an ability. A new kind is one line in `AbilityFilter.Kinds`. It also gives the icon on the cards. The second row chooses a set of pawns. The sets come from the catalog, so a new one needs no change here. Both filters count together, and a chosen set shows its ribbon with the number of owned pawns.
- **Commanders:** their list appears only when there is more than one to choose from.
- **Screen sizes:** the page needs a width of 1080. From 1384, on an unfolded phone or a tablet, the grids get a fourth column and the case stays centered. The details window covers the menu's bar too, so it keeps clear of the camera hole and system bars itself, and its figure shrinks when the screen is short.
- **Touch:** everything reacts over at least 144x144 units, which is 48 dp on a 360 dp wide phone. `TouchButton` does it for buttons that look smaller.
- **Long names:** the text gets smaller until it fits.
- **Background:** drawn only for a whole screen. The menu draws it behind a tab.

## Texts

The module holds only its own `loadout.*` keys. The names and descriptions of pawns, abilities and commanders come from [`Shared/Balance/characters.json`](../../../Shared/Balance/README.md): App loads them under the keys that the server's catalog sends.

## Files

| File | Content |
| --- | --- |
| `LoadoutEditor.cs` | The edited loadouts and saving, without Godot types |
| `LoadoutScreen.cs`, `.tscn` | The screen |
| `PawnCase.cs`, `.tscn` | The case with the tabs, commander, places and status |
| `CollectionCard.cs` | Card of a pawn or commander with its price or state |
| `AbilityFilter.cs` | Kinds of abilities |

The cards, buttons, the window with details and prices, and the list that springs back are shared components from [`Client/Ui`](../../Ui/README.md).

## Tests and preview

`Tests/Client.Tests/LoadoutView` tests the editor, `Client/Tests/LoadoutView` the screen, including the layout and touch areas from 16:9 to 23:9, on an unfolded phone and on a tablet. To see the screen without a server:

```
godot --path Client res://Tests/LoadoutView/preview.tscn -- locale=pl
```

`tab=1` shows it as a tab of the menu. `locked=1` takes away some pawns, which then have a price. With `shots=/some/folder` it saves pictures of the main states and quits. `insets=130,70` keeps the top and bottom free, like a camera hole and a gesture bar do.
