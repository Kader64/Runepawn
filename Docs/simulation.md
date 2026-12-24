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

24 December 2026, 48 tiles, with the guaranteed 6, 2000 matches each:

| Players | Turns on average | Middle 80% | Minutes at 5 s |
| --- | --- | --- | --- |
| 2 | 168 | 132 to 208 | 14 |
| 3 | 336 | 264 to 418 | 28 |
| 4 | 568 | 444 to 716 | 47 |

Trapper wins most often: 59% with 2 players, where an equal share is 50%, and 34% with 4, where it is 25%. Jester and Assassin are the weakest with 4 players, at 21 to 22%.
