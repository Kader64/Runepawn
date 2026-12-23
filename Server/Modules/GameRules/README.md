# GameRules

The rules engine of a 1v1 match: a state and an action go in, a new state and events come out. It has no network, database, clock or randomness, so the same actions and rolls always give the same match.

## Contracts

| Contract | Use |
| --- | --- |
| `IGameRules` | implemented here, called by GameSession |
| `MatchSetup`, `MatchLoadout` | input of `CreateGame`; ability and commander uses come from here |
| `GameState`, `GameView` | full state for the server and the state without hidden information |
| `GameAction`, `LegalAction` | player intents and the list of allowed ones with a preview |
| `GameEvent`, `EmittedEvent` | what happened, in the order to play it, and who may see it |

Host finds the module by itself and registers it with `AddGameRules()`.

## Structure

| File | Contents |
| --- | --- |
| `GameRulesEngine` | turn flow, legal actions, view |
| `Play` | working copy of one action: moves, captures, traps, line of sight |
| `Track` | converts travelled steps into a place on the board |
| `GameBalance` | balance numbers that are not in the loadout definitions |
| `Abilities/` | one class per ability, `AbilityCatalog` connects them with pawns |

A new pawn needs a class in `Abilities/`, an entry in `AbilityCatalog` and tests.

## Notes for callers

- A wrong action from a player returns an error. Wrong dice or a wrong `MatchSetup` throw, because they come from the server.
- `CreateGame` checks that the ability id and kind in the loadout match the rules. The uses may differ freely.
- `Apply` ends the turn by itself when the player could only end it.
- The `LegalAction` preview ignores the opponent's hidden traps, also when the tile is trapped.
- `AbilityBlocked` is never emitted for now, because an immune pawn is not a legal target.

## Rule details

Agreed with Kader on December 23, 2026:

1. Only one pawn may stand on a tile. A pawn cannot end its move on an ally, but it can jump over one. Home has room for all four.
2. A trap works before the capture, so it protects the pawn standing on it.
3. The Wolf sees the whole lap of the track, also past the turn to its home lane.
4. The Scent bonus is not optional. A Wolf that would overshoot home because of it cannot move.
5. Passive abilities work right after leaving the start base. Only `ACTIVE` and `ACTIVE_TURN` wait until the end of the turn.
6. An `ACTIVE_TURN` ability may be used instead of the extra roll.
7. The Assassin cannot use Backstab when it would land before its own start tile.
8. The Jester cannot end its move on a tile with another pawn.
9. A pawn leaving the start base captures an enemy on the start tile. It cannot leave while an ally stands there.

Consequences of the rule of one pawn per tile, inferred by Claude:

- A pawn cannot end its move on a protected start tile where an enemy stands.
- The Jester cannot leave the start base while an enemy stands on the start tile, because it cannot capture.
- Teleport swaps two allied pawns, so it never meets a third one.
- When a roll allows no move, using an `ACTIVE` ability closes that roll: no reroll and no move follow. A poisoned pawn that cannot move can still be cured after a 6.

## Tests

```
dotnet test Tests/GameRules.Tests
```

They cover every rule and ability, and play 10,000 random matches. After every action the matches check the state, the preview, the secrecy of traps, and that the events alone rebuild the same board.
