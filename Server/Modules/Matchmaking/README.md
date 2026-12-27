# Matchmaking

Gathers players for a match: in the order they joined the queue, or in a room for friends. Every mode has its own queue: a duel needs two players, `FourPlayers` four, and a match against bots starts at once.

## Behavior

- **Joining:** the loadout must be ready to play, otherwise the reply carries the error from Loadout, e.g. `LoadoutIncomplete`. The player then gets `SearchStarted`, always before anything about the match.
- **Searching:** there is no time limit. It ends when all players are found, the player cancels or disconnects, or an error occurs.
- **Progress:** everyone who waits for four players gets `SearchProgress` with the names of all who wait, who agreed to start and the time until bots join, whenever something in it changes.
- **Starting early:** after 10 s 2 or 3 players who wait for four may agree to start (`StartNow`). When all have agreed, two play as `Duel1v1` and three as `FourPlayers` with 3 seats, without bots. After 30 s bots take the free places, and a lone player gets a `BotMatch`. The times are in [`matchmaking.json`](../../../Shared/Balance/README.md#matchmaking).
- **Bots:** `BotMatch` needs 1 to 3 bots and the other modes none, otherwise joining returns `InvalidRequest`. A block after leaving does not stop a match against bots.
- **Pairing:** a match is made as soon as it has all its players. They get the seats in the order in which they joined. Seats do not decide who starts.
- **One match at a time:** from pairing until `MatchCompleted` or `MatchCreationFailed`, joining returns `AlreadyInMatch`. Joining twice returns `AlreadyInQueue`.
- **Cancelling:** sends `SearchCancelled`. When the player is not waiting, for example because an opponent was just found, it returns `NotInQueue`.
- **Disconnecting:** removes the player from the queue. A player who is already paired stays in the match.
- **Leaving a match:** after `PlayerLeftMatch` the player can join again, although the match may still go on. If they left other players before bringing all pawns home, joining returns `SearchBlocked` with the time left in `RetryAfterMs`. The block grows with the number of leaves in the last 24 hours.
- **Failed match:** all its players get `SearchFailed` and can search again. They do not return to the queue by themselves.

The lengths of the block are in [`Shared/Balance/leave-penalty.json`](../../../Shared/Balance/README.md#penalty-for-leaving). The leaves are in the `matchmaking` database schema, so a restart does not clear them. The queue is kept in memory. After a server restart players must search again, and the module no longer knows about earlier matches.

A paired player is released only by an event from GameSession. Without that module, paired players stay blocked until the server restarts.

## Rooms

`Rooms` keeps the rooms in memory and `RoomService` answers the calls. Everyone in a room gets `RoomChanged` after every change, and every player who connects gets one too, with `null` when they are in no room.

- A room has a code of 6 characters and 4 places. It needs 2 players, and the owner sets how many of the free places bots take. A room full of players and bots refuses the next one with `RoomFull`.
- Being ready needs a complete loadout. Every change of who is in the room takes it back. The owner always counts as ready, because they start the match.
- When the owner leaves, the one who joined first takes over. A room without players is gone.
- A player who disconnects is `Away` and keeps the place for 5 minutes, e.g. to send the code from another app.
- During the match its players are `Playing`. The room stays open, and each of them is back in it when the match ends or they leave it.
- A player in a room cannot join the queue. The block after leaving a match does not apply to rooms, and leaving a match with friends is no leave.

## Contracts used

| Implements | Calls | Publishes | Handles |
| --- | --- | --- | --- |
| `IMatchmakingService`, `IRoomService` | `ILoadoutService`, `IPlayerDirectory`, `IPlayerNotifier`, `IServerEventBus` | `MatchFound` | `PlayerConnected`, `PlayerDisconnected`, `MatchCreationFailed`, `PlayerLeftMatch`, `MatchCompleted` |

It sends `SearchStarted`, `SearchProgress`, `SearchCancelled`, `SearchFailed` and `RoomChanged`.

## Tests

```
dotnet test Tests/Matchmaking.Tests
```

The tests use fakes instead of other modules. They need PostgreSQL: they start it in Docker, or use the server from `RUNEPAWN_TEST_POSTGRES`.
