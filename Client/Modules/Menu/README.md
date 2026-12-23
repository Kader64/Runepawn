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
| `IBackButtonHandler` | On `Home`, back cancels a search, lets the mounted Loadout tab close what it has open, or returns to the Battle tab. On the Battle tab App closes the game. |
| `ConnectionStateChanged` | Shows that the connection is being restored. |
| `AssetFolders`, `ModelNames`, `UiNames`, `ThemeVariations` | The look of the main screen and the 3D pawns on its podium. |

On `MatchReady` Menu only shows the `Match` screen. MatchView finds the match with `GetActiveMatchAsync` and joins it.

## Layout of the Battle tab

`BattlePage` holds the positions of all parts for a 1080x2400 and a 1080x1920 screen and interpolates between them, so a change of the design is a change of its table. The podium always keeps the ratio of its picture.

Check the colors of the pawns with the Vulkan renderer, which phones use (`--rendering-method mobile`). The OpenGL one shows them darker.

## Phone sizes

The view is at least 1080x1920, and App takes the safe area off it. Screens keep to these rules, which `Every_screen_fits_and_can_be_touched_on_every_phone` checks in both languages:

- The content stays 1080 wide in the middle. Only backgrounds fill a wider screen and the strips of the safe area (`WholeScreen`).
- Everything fits in 1080x1720, also with an error message.
- Everything the player taps is at least 144x144, which is 48 dp on a phone 360 dp wide.

## A screen mounted as a tab

- It gets the area from the top of the safe area to the tab bar, and the background is already behind it.
- The chosen tab sticks out about 40 above the bar, over the bottom edge of the page.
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
| `--top-inset=100` | Leaves a strip free at the top, as on a phone with a camera hole |
| `--bottom-inset=60` | Leaves a strip free at the bottom, as on a phone with a navigation bar |
| `--search-for=65` | Starts a search at once, as if it had already lasted this long |

## Sounds

`Sounds/build_sounds.py` generates the music and the click. The music loops, which is set in its `.import` file.

## Tests

`Tests/Client.Tests/Menu` covers the order of replies and messages during login and search. `Client/Tests/Menu` runs the real screens in the engine with `FakeServer` in place of Network.
