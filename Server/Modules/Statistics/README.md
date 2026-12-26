# Statistics

Remembers every match of every player and counts what the profile shows: matches of each mode, pawns captured and lost, favorite characters and the last matches.

## Contracts used

| Implements | Handles | Calls |
| --- | --- | --- |
| `IStatisticsService` | `MatchCompleted`, `MatchPaid` | `IMatchArchive` |

## Behavior

- **Counting:** the answer is counted from the matches of the player on every request, so a changed rule also covers the past.
- **Forfeited match:** the player takes the last place, also when the bot won for them. An aborted match does not count at all.
- **Matches against bots and with friends:** only in their own mode and among the last matches. They do not count for the pawns on the board or the favorites.
- **Best pawn:** the highest percent of wins, from 10 matches. Among equal pawns the one with more matches wins, then the one played last.
- **Streak:** wins in a row in one mode.
- **Repeated events:** a match is saved once for each player. The points come in an event of their own, before or after the match.
- **Old matches:** on the first start the module takes over what GameSession saved before. These matches have no loadout, no points and no numbers of pawns, and the oldest ones have only the winner. When it fails, the next start tries again.

## Database

Schema `statistics`, created at the start: `matches` (one row per player and match), `points`, `old_matches`. It has no foreign keys to other modules.

## Tests

```
dotnet test Tests/Statistics.Tests
```

They need PostgreSQL. They start it in Docker, or use the server from `RUNEPAWN_TEST_POSTGRES`.
