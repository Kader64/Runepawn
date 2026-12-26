# ProfileView

The player's own profile: name, level, collection, statistics, favorite characters and the last matches. Menu opens it over its tabs after a touch of the player's name.

## Contracts

| Contract | How ProfileView uses it |
| --- | --- |
| `IScreen` | Implements, in `ProfileScreen` |
| `IBackButtonHandler` | Implements: closes the window with the name. Otherwise Menu closes the profile |
| `IProfileClient` | Reads the profile and the statistics, changes the name |
| `IEconomyClient` | Only `GetWalletAsync`, for the level |
| `ILoadoutClient` | The catalog once, and the collection with every reading |
| `TabRequested` | Publishes with `Home`, to go back |
| `ILocalizer` | Texts with numbers and dates |

## Behaviour

- **Fresh data:** everything is read again each time the profile opens. After a failure the last known numbers stay.
- **Modes:** the list starts with the mode played last and keeps the choice of the player.
- **Friends:** matches from a room have their own tab, and do not count anywhere else but in the last matches.
- **Favorites and the board** count only matches against other players, as the server does. A missing character leaves an empty place.
- **Points of a match** are missing when the server does not know them, or when the player left.
- **Name:** the server checks it. While the next change has to wait, the window only says how long. The menu learns the new name from `NameChanged`, which Network publishes.

## Structure

| File | Contents |
| --- | --- |
| `ProfileState` | Everything the profile knows and does, without Godot types |
| `ProfileTexts` | Texts with numbers, dates and plural forms |
| `ProfileScreen` | The list |
| `NameWindow` | The change of the name |

The distances are in [`Docs/ui-style.md`](../../../Docs/ui-style.md), and the shared parts in [`Client/Ui`](../../Ui/README.md).

## Trying it without a server

```
godot --path Client res://Tests/ProfileView/preview.tscn -- locale=pl
```

`new=1` shows a player without a match, `large=1` very large numbers, and `shots=/tmp/profile` saves pictures and quits.

## Tests

`Tests/Client.Tests/ProfileView` covers `ProfileState`. `Client/Tests/ProfileView` runs the real screen in the engine. Both use `FakeServer` in place of the server.
