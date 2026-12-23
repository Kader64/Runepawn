# LoadoutView

The screen where the player browses pawns and commanders and builds a loadout. It works as a whole screen (`ScreenId.Loadout`) and as a tab of the main menu. In a tab it hides its own Menu button.

## Contracts

| Contract | How LoadoutView uses it |
| --- | --- |
| `IScreen` | Implements, in `LoadoutScreen` |
| `ILoadoutClient` | Reads the catalog, collection and loadout once, when the screen opens. Saves the loadout |
| `IScreenNavigator` | Returns to `Home`. `Current` tells whether the screen is a tab |
| `ILocalizer` | Texts with numbers |
| `AssetFolders`, `IconNames`, `ModelNames` | Pictures of pawns, abilities and commanders |
| `SoundNames`, `AudioBuses` | Click of every button and card, also in a tab |

## Behaviour

- **Saving:** there is no Save button. Every change that leaves the loadout complete is saved at once. An incomplete loadout is never sent, so the server keeps the last complete one. After an error the choice stays on the screen with a Retry button.
- **One request at a time:** changes made during a save are sent after it, only the newest state. A save that is running when the screen closes still finishes.
- **Swapping:** with a full loadout, the player picks a pawn and then points at the slot it should take. A pawn already in the loadout trades places, so there are no duplicates.
- **Not owned:** such pawns and commanders are darkened and can only be viewed.
- **Pictures:** `Assets/Icons/<name>.png` is used when it exists. Otherwise the picture is rendered once from the 3D model.

## Texts

Besides its own `loadout.*` keys, the module holds the names and descriptions of the whole catalog: `pawn.<id>.name`, `ability.<id>.name`, `ability.<id>.description`, `commander.<id>.name` and `commander.<id>.description`. The server sends these keys and other modules may translate them. A new pawn needs its texts here.

## Files

| File | Content |
| --- | --- |
| `LoadoutEditor.cs` | The edited loadout and saving, without Godot types |
| `LoadoutScreen.cs`, `.tscn` | The screen |
| `DetailsSheet.cs` | Sheet with the description and the action |
| `SlabButton.cs` | Card of a pawn, slot or commander |
| `FigurePictures.cs`, `Look.cs` | Pictures, colors and shapes |

## Tests and preview

`Tests/Client.Tests/LoadoutView` tests the editor, `Client/Tests/LoadoutView` the screen, including the layout on 16:9 and 20:9. To see the screen without a server:

```
godot --path Client res://Tests/LoadoutView/preview.tscn -- locale=en
```

With `shots=/some/folder` it saves pictures of the main states and quits.
