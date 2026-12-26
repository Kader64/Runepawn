# Simulating matches

Shows how long matches take and how often each pawn is in the winning loadout. Use it before and after a change of rules or balance.

```
RUNEPAWN_SIMULATE=2000 dotnet test Tests/Bot.Matches.Tests -c Release --filter Simulate_matches --logger "console;verbosity=detailed"
```

It plays that many matches between bots with 2, 3 and 4 players, in about a minute. Without the variable the simulation does nothing.

- The bot is simple and picks some moves at random, so runs differ. Compare averages, and ignore differences smaller than about 3 standard errors.
- The minutes assume 5 s a turn. That is a guess, not a measurement of people.
- Both sides always have the Oracle, so commanders are not compared.

## Baseline

Not measured yet for version 1.0, which has 40 tiles, no home lane and no double moves. The numbers of the old board, for comparison:

24 December 2026, 48 tiles and 4 of the home lane, with the guaranteed 6, double moves after 30 rounds and the turn limit of 60 or 75, 2000 matches each:

| Players | Turns on average | Middle 80% | Minutes at 5 s | Longest | Matches that reach the limit | Winner chosen by the limit |
| --- | --- | --- | --- | --- | --- | --- |
| 2 | 105 | 92 to 120 | 9 | 10 | 11% | 11% |
| 3 | 187 | 163 to 212 | 16 | 19 | 10% | 2% |
| 4 | 275 | 249 to 297 | 23 | 25 | 54% | 5% |

Before double moves and the limit the averages were 14, 28 and 47 minutes.

Trapper wins most often: 56% with 2 players, where an equal share is 50%, and 32% with 4, where it is 25%. Jester is the weakest, at 46% and 19%.
