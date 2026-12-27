# Contracts

The shared language of the Runepawn modules: ids, messages, events, error codes and interfaces. It has no game logic and no external packages. Every module references only this project.

| Folder | Contents |
| --- | --- |
| `Common` | ids, `Error` and `Result`, protocol version, REST routes, hub method names |
| `Identity`, `Loadout`, `Economy`, `Matchmaking`, `Match`, `Statistics` | messages and the server interface of the module (`Match` is GameSession) |
| `Game` | game state, actions, events, `IGameRules`, `IBotPlayer` |
| `Server` | server bus and events, `IPlayerNotifier` |
| `Client` | client bus, screens, settings, Network interfaces |
| `Assets` | folders and fixed names of models, effects, sounds and interface graphics |
| `Json` | `ContractsJson`, the only JSON settings |

## Who implements what

| Interface | Implemented by | Used by |
| --- | --- | --- |
| `IServerEventBus`, `IPlayerNotifier` | Host | server modules |
| `IIdentityService` | Identity | Host |
| `IPlayerDirectory` | Identity | GameSession, Matchmaking |
| `ILoadoutService` | Loadout | Host, Matchmaking, GameSession, Economy |
| `IEconomyService` | Economy | Host |
| `IMatchmakingService`, `IRoomService` | Matchmaking | Host |
| `IStatisticsService` | Statistics | Host |
| `IGameSessionService` | GameSession | Host |
| `IMatchArchive` | GameSession | Statistics |
| `IGameRules` | GameRules | GameSession |
| `IBotPlayer` | Bot | GameSession |
| `IClientEventBus`, `IScreenNavigator`, `ILocalizer` | App | client modules |
| `ISettingsStore` | Menu | App, client modules |
| `ISessionClient`, `ILoadoutClient`, `IEconomyClient`, `IProfileClient`, `IMatchmakingClient`, `IRoomClient`, `IMatchClient` | Network | client modules |
| `IScreen` | Menu, LoadoutView, MatchView | App |
| `IBackButtonHandler` (optional) | any screen | App |

## From the Play button to the end of a match

1. The client calls `JoinQueue`. Matchmaking checks the loadout and sends `SearchStarted`.
2. Matchmaking gathers the players of the mode and publishes `MatchFound`. In a four-player search everyone waiting gets `SearchProgress`. After a while they can start with fewer players (`StartNow`), and later bots take the free places. A bot match is found at once.
3. GameSession fetches the loadouts, creates the game through `IGameRules` and sends `MatchReady`. On an error it publishes `MatchCreationFailed`, and Matchmaking sends `SearchFailed`.
4. The client calls `JoinMatch` and receives `MatchSnapshot`. It returns after a disconnection the same way.
5. The active player receives an `ActionPrompt` with a number and the list of legal actions, and answers with `SubmitAction` carrying that number.
6. All players receive `MatchUpdate`: the events to play and the state after them.
7. A player with all pawns home gets a place (`PlayerFinished`) and has no more turns. When only one player is left, or the last round is over, GameSession sends `MatchEnded` and publishes `MatchCompleted`.
8. Economy pays the players, sends each of them `MatchRewarded` and publishes `MatchPaid`. Statistics saves the match for the profile.

A player who calls `LeaveMatch` is out at once. GameSession publishes `PlayerLeftMatch`, and Matchmaking lets the player search again or blocks the search for a while: `JoinQueue` then returns `SearchBlocked` with `RetryAfterMs`.

## Rooms for friends

A player calls `CreateRoom` and gives its code to friends, who call `JoinRoom`. Everyone in the room gets `RoomChanged` after each change, and every player who connects gets it too, with `null` when they are in no room. When all have called `SetReady`, the owner calls `StartRoom` and Matchmaking publishes `MatchFound` with the mode `Friends`. From there the match is like any other. After it the players are in the same room again.

## Rules for modules

- **JSON:** Host and Network configure SignalR and REST with `ContractsJson.Configure`. Do not create other options.
- **SignalR:** the server only sends `ServerEnvelope`. Without the envelope SignalR loses the `type` field.
- **Secrecy:** `GameState` never leaves the server. Players and the bot get `GameView`, and events with `OnlyVisibleToSeat` go only to that seat. No rule uses it now. Events and decisions are numbered separately for each player.
- **Names:** a server module is the project and namespace `Runepawn.Server.<Module>`, a client module is the namespace `Runepawn.Client.<Module>`. Its folder in `Modules/` has the same name as the module. The architecture test relies on this.
- **Registration:** a server module exposes `Add<Module>(this IServiceCollection)`, which Host calls.

## Changing a contract

When several modules use the change, make it in a separate pull request before changing them. When only one does, change both in one pull request. Add a new message to `ContractsJsonContext` and `Samples.cs`, and a derived class also to `[JsonDerivedType]`. The tests detect omissions. When an older version would not understand the change, raise `ProtocolVersion.Current`.

## Tests

```
dotnet test Runepawn.slnx
```

`Tests/Contracts.Tests` writes and reads every message, also through the SignalR protocol. `Tests/Architecture.Tests` fails the build when a module uses another module.
