# LoadoutView

The screen where the player browses pawns and commanders and builds a loadout. It works as a whole screen (`ScreenId.Loadout`) and as a tab of the main menu. In a tab it hides its own Menu button.

## Contracts

| Contract | How LoadoutView uses it |
| --- | --- |
| `IScreen` | Implements, in `LoadoutScreen` |
| `IBackButtonHandler` | Implements: closes the details, then cancels a swap. The menu has to pass the press on to a tab |
| `ILoadoutClient` | Reads the catalog, collection and loadout once, when the screen opens. Saves the loadout |
| `IEconomyClient` | Reads the prices of missing pawns and commanders. Without an answer the screen works and shows no prices |
| `IScreenNavigator` | Returns to `Home`. `Current` tells whether the screen is a tab |
| `ILocalizer` | Texts with numbers |
| `AssetFolders`, `UiNames` | Interface graphics and the drawn cards of the characters |
| `ThemeVariations` | Looks of all buttons, panels and labels |
| `SoundNames`, `AudioBuses` | Click of every button and card, also in a tab |

## Behaviour

- **Case:** the loadout is a case with four recesses for the cards of pawns and a strip with the commander below them. It scrolls together with the collection. The strip also carries the status: what is missing stands next to the commander, and a swap or a failed save takes the whole strip.
- **Saving:** there is no Save button. Every change that leaves the loadout complete is saved at once. An incomplete loadout is never sent, so the server keeps the last complete one. After an error the choice stays on the screen and a touch of the status line repeats the save.
- **One request at a time:** changes made during a save are sent after it, only the newest state. A save that is running when the screen closes still finishes.
- **Swapping:** with a full loadout, the player picks a pawn and then points at the place it should take. A touch of the status line or the back button cancels. A pawn already in the loadout trades places, so there are no duplicates.
- **Not owned:** such pawns and commanders are darkened and can only be viewed. One that is for sale shows its price in Crowns, and a note says that the shop unlocks it. When something is missing, the collection and prices are read again each time the tab appears, so a bought pawn is there at once.
- **Cards:** every character is a drawn card from `AssetFolders.Cards`: the mountains and the frame of its set, and the character between them. The layers and their places are described at `CardNames`. A character without a drawing shows an empty card, and one without a set gets the frame of the Heralds of Doom.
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
| `LoadoutEditor.cs` | The edited loadout and saving, without Godot types |
| `LoadoutScreen.cs`, `.tscn` | The screen |
| `PawnCase.cs`, `.tscn` | The case with the commander, places and status |
| `CharacterCard.cs` | The layers of a drawn card, with its name and icons |
| `CollectionCard.cs` | Button with the card of a pawn or commander, and the price |
| `DetailsSheet.cs` | Window with one sentence about the ability, the action, and the exact rules after a touch of "Details" |
| `RuleText.cs` | A description in the scheme from [`Shared/Balance`](../../../Shared/Balance/README.md#descriptions) |
| `TouchButton.cs` | Button with a touch area larger than its look |
| `AbilityFilter.cs` | Kinds of abilities |
| `Stage.cs`, `Look.cs` | The alcove in the details window and helpers |

## Tests and preview

`Tests/Client.Tests/LoadoutView` tests the editor, `Client/Tests/LoadoutView` the screen, including the layout and touch areas from 16:9 to 23:9, on an unfolded phone and on a tablet. To see the screen without a server:

```
godot --path Client res://Tests/LoadoutView/preview.tscn -- locale=pl
```

`locked=1` takes away some pawns, which then have a price. With `shots=/some/folder` it saves pictures of the main states and quits. `insets=130,70` keeps the top and bottom free, like a camera hole and a gesture bar do.
