# Menu

Everything between launching the game and entering a match: loading, guest entry, the home screen with tabs, the search for an opponent, settings and menu sound.

| Screen | What it does |
| --- | --- |
| `Loading` | Logs a returning player in, checks for an ongoing match and moves on. A failure shows the reason and a retry button. |
| `Login` | Guest entry, for a new player, after logging out and when the session expires. |
| `Home` | Four tabs: Shop, Loadout, Battle and Settings, changed with the bottom bar or a swipe. A touch of the player's name opens the profile over them. The Battle tab has the game mode, and the search covers the whole screen. |
| `Settings` | Volume, the automatic move, language and log out. Also a tab of `Home`. |

## Contracts used

| Contract | How Menu uses it |
| --- | --- |
| `ISettingsStore`, `SettingsChanged` | Implements and publishes. Settings are kept in `user://menu.cfg`, together with the last chosen game mode and number of bots. |
| `AudioBuses` | Sets the volume of both buses. The music gets `SettingsStore.MusicGain` on top of its slider. |
| `ISessionClient` | `CurrentPlayer` is `null` only for a player who has to log in. |
| `IMatchClient` | Only `GetActiveMatchAsync`, to return to an ongoing match after launch. |
| `IMatchmakingClient` | Joins and leaves the queue. `GetLeavePenaltyAsync` and the error `SearchBlocked` say how long a player who left a match has to wait: a countdown (`SearchBlock`) then takes the place of the Play button. |
| `SearchProgress` | Shows who waits in a search for four players, who agreed to start now (`StartNowAsync`) and when bots join. |
| `IRoomClient`, `RoomChanged` | Matches with friends, see [Rooms](#rooms). |
| `SearchStarted`, `SearchCancelled`, `SearchFailed`, `MatchReady` | Follow the search. Network also reports a connection lost during a search as `SearchFailed`. |
| `ILoadoutClient` | Only `GetLoadoutAsync`, to show the player's pawns on the Battle tab. While a pawn or the commander is missing, Play is blocked, the line below it says what is missing, and a touch opens the loadout. |
| `LoadoutSaved` | Updates the pawns and the Play button at once after a change in the loadout tab. |
| `IEconomyClient` | Only `GetWalletAsync`, to show both balances each time the Battle tab opens. Without an answer the last ones stay. |
| `MatchRewarded` | `MatchEarnings` keeps it until the Battle tab is open. Then the Crowns and Runes of the match fly to the balances (`EarnedCurrency` from `Client/Ui`). |
| `TabRequested` | A tab asks for another one, for example the shop for the loadout. `Home` closes the profile. Ignored during a search. |
| `NameChanged` | The new name and avatar on `Home` and in the settings. |
| `IScreenNavigator` | Changes screens and mounts `Shop`, `Loadout` and `Settings` as tabs. A touch of the player's name mounts `Profile` over the tabs and their bar. |
| `IBackButtonHandler` | On `Home`, back cancels a search, lets the mounted Shop or Loadout tab close what it has open, closes the profile, or returns to the Battle tab. On the Battle tab App closes the game. |
| `ConnectionStateChanged` | While the connection is being restored, `ConnectionBar` stands above the tab bar on every tab. `ConnectionStatus` remembers the state for a screen that opens later. |
| `AssetFolders`, `UiNames`, `ThemeVariations` | The look of the main screen. The podium with the pawns is `PawnPodium` from [`Client/Ui`](../../Ui/README.md). |

On `MatchReady` Menu only shows the `Match` screen. MatchView finds the match with `GetActiveMatchAsync` and joins it.

## Layout by a table

`DesignedPage` from [`Client/Ui`](../../Ui/README.md) places its children by a table with their areas on a 1080x2400 and a 1080x1920 screen and interpolates between them, so a change of the design is a change of the table. `BattlePage`, `WelcomePage` (login and loading), `RoomPage` and `SearchPage` are such pages. The podium always keeps the ratio of its picture.

The game uses the OpenGL renderer (Compatibility) on every device, because it is faster on phones. The Vulkan one shows the same scene paler, so do not judge colors with `--rendering-method mobile`.

## Windows and game modes

`LanguageWindow` and `ModeWindow` are a `TitledWindow` from [`Client/Ui`](../../Ui/README.md). A tap beside it, its cross and the back button close it.

`ModeOption.All` is the list of game modes. `ModeChoice` adds the number of bots.

## Offers during a search

`MatchSearch` offers something after 10 seconds. In 1v1 it is a match with one bot: the client leaves the queue and joins `BotMatch`, and an opponent found in the meantime is played instead. In 1v1v1v1 it is starting without the missing players, when the server says so.

## Rooms

`FriendsRoom` keeps the last `RoomChanged` from the launch to the logout, so the player is back in the room after a match. Play in the mode `Friends` opens `FriendsWindow`, which creates a room or joins one with a code. A pasted message may contain the code anywhere.

While the player is in a room, `RoomPage` takes the place of the Battle tab. The other tabs still work, for example to change the loadout. A room that ended without the player's own doing leaves a message on the Battle tab.

`RoomPage` compares every room with the one before and moves only what has changed, so a message with the same room moves nothing.

## Phone sizes

The view is at least 1080x1920, and App takes the safe area off it. Screens keep to these rules, which `Every_screen_fits_and_can_be_touched_on_every_phone` checks in both languages:

- The content stays 1080 wide in the middle. Only backgrounds fill a wider screen and the strips of the safe area (`WholeScreen`).
- Everything fits in 1080x1720, also with an error message.
- Everything the player taps is at least 144x144, which is 48 dp on a phone 360 dp wide.

## A screen mounted as a tab

- It gets the area from the top of the safe area to the tab bar, and the background is already behind it.
- The chosen tab is marked inside the bar, so nothing covers the page.
- `TabPager` reads horizontal swipes before the controls do, and cancels the press, so a swipe never clicks. A swipe that starts on a `Slider`, or on a `ScrollContainer` that has something to scroll sideways, moves that control instead.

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
| `--pawns=2`, `--no-commander=1` | The loadout is incomplete |
| `--opponent-after=8` | Seconds until an opponent is found |
| `--earned=180`, `--earned-runes=10` | The player returns from a match that gave this much. With `--screen=Home` |
| `--offline=1` | The connection breaks after two seconds. With `--tab=0` to `3` on this tab |
| `--top-inset=100` | Leaves a strip free at the top, as on a phone with a camera hole |
| `--bottom-inset=60` | Leaves a strip free at the bottom, as on a phone with a navigation bar |
| `--mode=bots` | Opens the list of modes with this one marked (`duel`, `four`, `friends`, `bots`). With `--search-for` the search is for this mode |
| `--room=alone` | The player is in a room: `alone`, `bots`, `waiting` or `ready` as its owner, `member` in the room of a friend |
| `--press=Mode` | Presses the button with this name after a second, for example to open a window |
| `--blocked-for=107` | The player left a match and must wait this many seconds |
| `--screenshot=/tmp/menu.png` | Saves a picture after three seconds and quits |
| `--search-for=12` | Starts a search at once, as if it had already lasted this long |

## Sounds

`Sounds/build_sounds.py` generates the music. It loops, which is set in its `.import` file.

`LevelBadge` and `SearchOverlay` play `SoundNames.LevelUp` and `SoundNames.MatchFound`. The match opens 0.5 s after `MatchReady`, when the ring has shone.

## Tests

`Tests/Client.Tests/Menu` covers the order of replies and messages during login and search. `Client/Tests/Menu` runs the real screens in the engine with `FakeServer` in place of Network.
