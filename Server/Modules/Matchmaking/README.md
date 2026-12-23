# Matchmaking

Pairs players who search for a 1v1 match, in the order they joined the queue.

## Behavior

- **Joining:** the loadout must be ready to play, otherwise the reply carries the error from Loadout, e.g. `LoadoutIncomplete`. The player then gets `SearchStarted`, always before anything about the match.
- **Searching:** there is no time limit. It ends when an opponent is found, the player cancels or disconnects, or an error occurs.
- **Pairing:** the two players who have waited longest are paired at once. The one who waited longer gets seat 0. Seats do not decide who starts.
- **One match at a time:** from pairing until `MatchCompleted` or `MatchCreationFailed`, joining returns `AlreadyInMatch`. Joining twice returns `AlreadyInQueue`.
- **Cancelling:** sends `SearchCancelled`. When the player is not waiting, for example because an opponent was just found, it returns `NotInQueue`.
- **Disconnecting:** removes the player from the queue. A player who is already paired stays in the match.
- **Failed match:** both players get `SearchFailed` and can search again. They do not return to the queue by themselves.

The queue is kept in memory, so the module has no database schema. After a server restart players must search again, and the module no longer knows about earlier matches.

A paired player is released only by an event from GameSession. Without that module, paired players stay blocked until the server restarts.

## Contracts used

| Implements | Calls | Publishes | Handles |
| --- | --- | --- | --- |
| `IMatchmakingService` | `ILoadoutService`, `IPlayerNotifier`, `IServerEventBus` | `MatchFound` | `PlayerDisconnected`, `MatchCreationFailed`, `MatchCompleted` |

It sends `SearchStarted`, `SearchCancelled` and `SearchFailed`.

## Tests

```
dotnet test Tests/Matchmaking.Tests
```

The tests use fakes instead of other modules and need no database.
