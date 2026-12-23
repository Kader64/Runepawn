# Menu

Everything between launching the game and entering a match: loading, guest entry, the home screen with tabs, the search for an opponent, settings and menu sound.

| Screen | What it does |
| --- | --- |
| `Loading` | Logs a returning player in, checks for an ongoing match and moves on. A failure shows the reason and a retry button. |
| `Login` | Guest entry, for a new player, after logging out and when the session expires. |
| `Home` | Three tabs: Loadout, Battle and Settings, changed with the bottom bar or a swipe. |
| `Settings` | Volume, language and log out. Also a tab of `Home`. |

## Contracts used

| Contract | How Menu uses it |
| --- | --- |
| `ISettingsStore`, `SettingsChanged` | Implements and publishes. Settings are kept in `user://menu.cfg`. |
| `AudioBuses` | Sets the volume of both buses. |
| `ISessionClient` | `CurrentPlayer` is `null` only for a player who has to log in. |
| `IMatchClient` | Only `GetActiveMatchAsync`, to return to an ongoing match after launch. |
| `IMatchmakingClient` | Joins and leaves the queue. |
| `SearchStarted`, `SearchCancelled`, `SearchFailed`, `MatchReady` | Follow the search. Network also reports a connection lost during a search as `SearchFailed`. |
| `ILoadoutClient` | Only `GetLoadoutAsync`, to show the player's pawns on the Battle tab. |
| `IScreenNavigator` | Changes screens and mounts `Loadout` and `Settings` as tabs. |
| `IBackButtonHandler` | On `Home`, back cancels a search or returns to the Battle tab. On the Battle tab App closes the game. |
| `ConnectionStateChanged` | Shows that the connection is being restored. |
| `AssetFolders`, `ModelNames` | 3D pawns on the Battle tab. Plain shapes are drawn while any of the models is missing. |

On `MatchReady` Menu only shows the `Match` screen. MatchView finds the match with `GetActiveMatchAsync` and joins it.

## A screen mounted as a tab

- It gets the area between the top bar and the bottom bar, and the backdrop is already behind it.
- `TabPager` reads horizontal swipes before the controls do, and cancels the press, so a swipe never clicks. A swipe that starts on a `Slider` moves the slider.

## Trying it without a server

```
godot --path Client res://Tests/Menu/demo.tscn -- --opponent-after=8
```

| Argument | Effect |
| --- | --- |
| `--new-player=1` | Starts as a new player |
| `--screen=Home` | Starts on another screen |
| `--language=pl` | Sets the language |
| `--login-error=NoConnection`, `--join-error=LoadoutIncomplete` | The fake server refuses with this `ErrorCode` |
| `--opponent-after=8` | Seconds until an opponent is found |
| `--search-for=65` | Starts a search at once, as if it had already lasted this long |

## Sounds

`Sounds/build_sounds.py` generates the music and the click. The music loops, which is set in its `.import` file.

## Tests

`Tests/Client.Tests/Menu` covers the order of replies and messages during login and search. `Client/Tests/Menu` runs the real screens in the engine with `FakeServer` in place of Network.
