# Matchmaking

Gathers players for a match, in the order they joined the queue. Every mode has its own queue: a duel needs two players, `FourPlayers` four, and a match against bots starts at once.

## Behavior

- **Joining:** the loadout must be ready to play, otherwise the reply carries the error from Loadout, e.g. `LoadoutIncomplete`. The player then gets `SearchStarted`, always before anything about the match.
- **Searching:** there is no time limit. It ends when all players are found, the player cancels or disconnects, or an error occurs.
- **Progress:** everyone who waits for four players gets `SearchProgress` with the names of all who wait, whenever one joins or leaves.
- **Bots:** `BotMatch` needs 1 to 3 bots and the other modes none, otherwise joining returns `InvalidRequest`. A block after leaving does not stop a match against bots.
- **Pairing:** a match is made as soon as it has all its players. They get the seats in the order in which they joined. Seats do not decide who starts.
- **One match at a time:** from pairing until `MatchCompleted` or `MatchCreationFailed`, joining returns `AlreadyInMatch`. Joining twice returns `AlreadyInQueue`.
- **Cancelling:** sends `SearchCancelled`. When the player is not waiting, for example because an opponent was just found, it returns `NotInQueue`.
- **Disconnecting:** removes the player from the queue. A player who is already paired stays in the match.
- **Leaving a match:** after `PlayerLeftMatch` the player can join again, although the match may still go on. If they left other players before bringing all pawns home, joining returns `SearchBlocked` with the time left in `RetryAfterMs`. The block grows with the number of leaves in the last 24 hours.
- **Failed match:** all its players get `SearchFailed` and can search again. They do not return to the queue by themselves.

The lengths of the block are in [`Shared/Balance/leave-penalty.json`](../../../Shared/Balance/README.md#penalty-for-leaving). The leaves are in the `matchmaking` database schema, so a restart does not clear them. The queue is kept in memory. After a server restart players must search again, and the module no longer knows about earlier matches.

A paired player is released only by an event from GameSession. Without that module, paired players stay blocked until the server restarts.

## Contracts used

| Implements | Calls | Publishes | Handles |
| --- | --- | --- | --- |
| `IMatchmakingService` | `ILoadoutService`, `IPlayerDirectory`, `IPlayerNotifier`, `IServerEventBus` | `MatchFound` | `PlayerDisconnected`, `MatchCreationFailed`, `PlayerLeftMatch`, `MatchCompleted` |

It sends `SearchStarted`, `SearchProgress`, `SearchCancelled` and `SearchFailed`.

## Tests

```
dotnet test Tests/Matchmaking.Tests
```

The tests use fakes instead of other modules. They need PostgreSQL: they start it in Docker, or use the server from `RUNEPAWN_TEST_POSTGRES`.
