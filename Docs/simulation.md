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

26 December 2026, 40 tiles, 4000 matches each, before and after slowness, bleeding, speed of 1 tile and the new Chronomancer. The Captain came later and has not been simulated, because Kader did not need it:

| Players | Turns on average | Minutes at 5 s | Matches that reach the limit | Winner chosen by the limit |
| --- | --- | --- | --- | --- |
| 2 | 113, then 114 | 9 | 50%, then 54% | 50%, then 54% |
| 3 | 215, then 216 | 18 | 77%, then 80% | 40%, then 46% |
| 4 | 297, then 297 | 25 | 99%, then 99% | 69%, then 72% |

The Siren gained the most in duels, from 54% to 59% of wins, and is now first there, before Trapper (57%) and Poisoner (55%). Kader then took 1 tile from her range, to 4, and the cure with a 6 from bleeding. Neither has been simulated. The other changes are too small to tell apart from chance.

The numbers of the old board, for comparison:

24 December 2026, 48 tiles and 4 of the home lane, with the guaranteed 6, double moves after 30 rounds and the turn limit of 60 or 75, 2000 matches each:

| Players | Turns on average | Middle 80% | Minutes at 5 s | Longest | Matches that reach the limit | Winner chosen by the limit |
| --- | --- | --- | --- | --- | --- | --- |
| 2 | 105 | 92 to 120 | 9 | 10 | 11% | 11% |
| 3 | 187 | 163 to 212 | 16 | 19 | 10% | 2% |
| 4 | 275 | 249 to 297 | 23 | 25 | 54% | 5% |

Before double moves and the limit the averages were 14, 28 and 47 minutes.

Trapper wins most often: 56% with 2 players, where an equal share is 50%, and 32% with 4, where it is 25%. Jester is the weakest, at 46% and 19%.
