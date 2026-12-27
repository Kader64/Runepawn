# Loadout

The catalog of pawns, their sets and commanders, the items each player owns, and the loadouts they saved.

## Contracts used

| Implements | Handles | Calls |
| --- | --- | --- |
| `ILoadoutService` | `PlayerRegistered` | nothing |

## Catalog

[`Shared/Balance/characters.json`](../../../Shared/Balance/README.md) holds every pawn, ability and commander with its limits of use, and the starter content of a new player. Change balance numbers there, not in code. The server does not start when the file contradicts itself, e.g. when the starter loadout names an unknown pawn.

A new player owns Wolf, Wizard, Snowman, Poisoner and Oracle, which are also the ready loadout. The rest comes from the shop. Items that leave the starter content stay with the players who have them. An item added to the starter content also goes to existing players when the server starts.

The text keys are `pawn.<id>.name`, `ability.<id>.name`, `ability.<id>.description`, `commander.<id>.name`, `commander.<id>.description` and `set.<id>.name`. The client translates them.

## Behavior

- `GrantAsync` gives a player more pawns and commanders, e.g. bought ones. A repeat changes nothing.
- `PlayerRegistered` can arrive more than once. A repeat changes nothing, also when the player has saved another loadout.
- A player without data, e.g. because the event was lost, receives the starter content on their first request.
- Every player has 3 loadouts, numbered from 1. They all start as the same one. The one saved last is active and plays in a match, so switching to another loadout is saving it again.
- An incomplete loadout, with fewer pawns or without a commander, is saved too. It blocks the start of every match until it is filled.
- The order of pawns in a loadout is kept, because it sets the pawn slots in a match.

| A loadout with | Error |
| --- | --- |
| more than 4 pawns | `InvalidRequest` |
| the same pawn twice | `LoadoutDuplicatePawn` |
| a pawn or commander that is unknown or not owned | `PawnNotOwned`, `CommanderNotOwned` |

`GetMatchLoadoutAsync` checks the saved loadout again and returns `LoadoutIncomplete` for any of these, and for fewer than 4 pawns or no commander.

## Database

Schema `loadout`, created at the start: `owned_pawns`, `owned_commanders`, `loadouts`. It has no foreign keys to other modules.

## Tests

```
dotnet test Tests/Loadout.Tests
```

The tests use a real PostgreSQL and start it in Docker by themselves. To use a running server instead, set `RUNEPAWN_TEST_POSTGRES` to its connection string. The tests create a temporary database there and delete it afterwards.
