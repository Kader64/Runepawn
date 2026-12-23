# MatchView

The match screen: 3D board, players, die, legal moves, abilities, turn time, inactivity warning and result. It plays server events in order and computes no rules.

## Contracts used

| Contract | How MatchView uses it |
| --- | --- |
| `IMatchClient` | Finds the active match, joins it, sends actions and presence |
| `ILoadoutClient.GetCatalogAsync` | Names, descriptions and kinds of abilities on the pawn card. Optional |
| `IClientEventBus` | `MatchSnapshot`, `MatchUpdate`, `MatchEnded`, `InactivityWarning`, `SeatControlChanged`, `ConnectionStateChanged` |
| `IScreenNavigator` | Shows `Home` after the match, or when there is none |
| `ILocalizer` | Own texts under `matchview.`. Texts of the catalog come from LoadoutView |
| `Board` | Size of the track, home lane and start tiles |
| `ModelNames`, `EffectNames`, `SoundNames`, `IconNames`, `AudioBuses.Effects` | Assets. A missing one has a simple replacement |

Whoever shows `ScreenId.Match` passes nothing: the screen asks for the active match by itself.

## Structure

| Folder | Content |
| --- | --- |
| `Logic/` | Runs without the engine. `MatchSession` orders messages and sends actions, `EventPlayer` turns events into animations, `TurnInput` turns taps into legal actions, `BoardLayout` knows where the tiles are |
| `Stage/` | 3D board, pawns, marks, effects and portraits |
| `Hud/` | Panels over the board |
| `MatchScreen` | Joins the three |

`Logic` sees the other two only as `IMatchStage` and `IMatchHud`.

## Behavior worth knowing

- **Order:** messages wait in a queue. When more than one waits, playback speeds up. The player can act only when the queue is empty.
- **State:** after the events of an update the board takes the positions from its `View`, so a mistake in an animation cannot last.
- **Gaps:** a missing event number makes the client join the match again. A snapshot stops all animations.
- **Starting draw:** `GameStarted` is normally already included in the first snapshot, so the draw is also shown for a snapshot of turn 1 with all pawns in the start base.
- **Colors:** the viewer is always blue and at the bottom, whichever seat they have.
- **Taps:** a pawn whose only action is a move goes at once. Otherwise its card opens. An ability always needs the Use button, and then a target if it has one.

## Looking at it without a server

```
dotnet build Client/Runepawn.Client.csproj
godot --path Client res://Tests/MatchView/match_demo.tscn
```

It plays a recorded match. Arguments for single moments and screenshots are described in `Client/Tests/MatchView/MatchDemo.cs`.

The recording comes from the real rules engine. Make it again after a change to the rules or the board:

```
dotnet run -c Release --project Tests/Client.MatchRecorder
```
