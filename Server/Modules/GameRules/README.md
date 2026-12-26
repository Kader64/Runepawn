# GameRules

The rules engine of a match of 2 to 4 players: a state and an action go in, a new state and events come out. It has no network, database, clock or randomness of its own: dice and draws (`Draw`) come from the caller, so the same actions and rolls always give the same match.

## Contracts

| Contract | Use |
| --- | --- |
| `IGameRules` | implemented here, called by GameSession |
| `MatchSetup`, `MatchLoadout` | input of `CreateGame`; ability and commander uses come from here |
| `GameState`, `GameView` | full state for the server and the state as one player sees it |
| `GameAction`, `LegalAction` | player intents and the list of allowed ones with a preview |
| `GameEvent`, `EmittedEvent` | what happened, in the order to play it, and who may see it |

Host finds the module by itself and registers it with `AddGameRules()`.

## Structure

| File | Contents |
| --- | --- |
| `GameRulesEngine` | turn flow, legal actions, view |
| `Rulebook` | what every pawn, commander, status and thing on the board does, put together from parts |
| `Play` | working copy of one action: moves, captures, statuses, line of sight |
| `Track` | converts travelled steps into a place on the board |
| `GameBalance` | kinds and numbers of abilities and commanders from `Shared/Balance/characters.json` |
| `Abilities/Active/` | parts of abilities that the player activates: `Targets` say whom, an `ActiveEffect` says what happens |
| `Abilities/Passive/` | parts that work on their own, some under a `Condition` |
| `Commander` | a commander: reroll, an order to a pawn, passive parts |
| `Statuses/` | what stays on a pawn, e.g. poison, and `WaitingEffect`: what waits for the next moved pawn. See the [effect dictionary](../../../Docs/effect-dictionary.md) |
| `BoardObjects/` | what pawns leave on the board, a trap or fire |

## Adding a pawn

1. Add the pawn to [`Shared/Balance/characters.json`](../../../Shared/Balance/README.md) with its texts, limits and numbers.
2. Add its ids to `PawnTypes` and `Abilities` in the contracts.
3. Put its ability together in `Rulebook`, e.g. a pawn that poisons enemies is `Active(id, Targets.EnemiesOnTrack, new ApplyStatus(StatusEffects.Poison, turns))`. More passive parts can follow the effect.
4. Only when no part fits, write a new `ActiveEffect`, `PassivePart`, `Status` or `BoardObject`. The other pawns do not change, and the engine changes only when a part must react to a moment that it does not report yet.
5. Tell the bot about it in its [`Playbook`](../Bot/README.md).

## Adding a commander

A commander is an entry in `Rulebook` too, made of the same parts as pawns:

- `Passives` work for all pawns of the player.
- `Order` is an `ActivePart` that the player gives to one of their pawns, with the action `UseCommander`. The pawn acts as if the ability were its own, so it must be on the board, and it must not be stunned or have just left the start base. No commander has an order yet.
- `CanReroll` repeats a roll. The result is always another one: when the dice repeat the first, `Draw` chooses from the other five.
- `SureSixAfterTurns` replaces the general number of turns before a guaranteed 6.

## Adding a thing on the board

A `BoardObject` says what happens to a pawn that stops on its tile, and what is left when its owner is gone. A trap keeps its state in `GameState.Traps` and fire in `GameState.Fires`. A tile has room for one thing, so `Play.PutObject` first removes what lies there. A new kind needs its own state and events in the contracts, a class in `BoardObjects/` and an entry in `Rulebook.Objects`.

## Limits of use

| Limit | Works |
| --- | --- |
| uses per life | an ability gets them all back when its pawn is captured |
| uses per match | only commanders |
| cooldown | ready again the given number of the owner's turns later; a capture does not shorten it |

An ability can have uses, a cooldown, both or neither.

## Notes for callers

- A wrong action from a player returns an error. Wrong dice or a wrong `MatchSetup` throw, because they come from the server.
- `CreateGame` checks that the ability id and kind in the loadout match the rules. The limits of use may differ freely.
- `Apply` ends the turn by itself when the player could only end it.
- The `LegalAction` preview lists no captures when a trap on the destination works first.
- `AbilityBlocked` is never emitted for now, because an immune pawn is not a legal target.

## Rule details

Agreed with Kader on December 23, 2026:

1. Only one pawn may stand on a tile. A pawn cannot end its move on an ally, but it can jump over one. Home has room for all four.
2. A trap works before the capture, so it protects the pawn standing on it.
3. The Wolf sees the whole lap of the track, also past its own home.
4. The Scent bonus is not optional.
5. Passive abilities work right after leaving the start base. Only `ACTIVE` and `ACTIVE_TURN` wait until the end of the turn.
6. An `ACTIVE_TURN` ability may be used instead of the extra roll.
7. The Assassin cannot use Backstab when it would land before its own start tile.
8. The Jester cannot end its move on a tile with another pawn.
9. A start tile protects nobody. A pawn leaving the start base captures an enemy that stands there, and cannot leave while an ally does.

The rules of the other characters are in `Docs/project-description.md`. Details of the engine:

- A Siren pulls at the start of her owner's turn, so the enemies always have a whole turn after her move. A pawn pulled into a trap or fire is captured.
- A Siren pulls the nearest pawns first, so they make room for those behind them.
- Fires count down at the start of their owner's turn, before a Siren pulls. A fire is lit after the move, when nothing on the new tile has captured Inferno.
- A pawn that would overshoot home enters it, whether because of the die, Scent or speed.
- Abilities work on the track, and not while the pawn is stunned. In home a pawn has only the parts of an ability of the kind `Home` (`Play.PassivesOf`). A stunned pawn that is captured counts as stunned, so a Phoenix does not return.
- `PawnZone.Home` has an index: the first pawn takes place 0, the farthest one. `Play.Locate` gives the first free one. The steps of every pawn in home are `Board.HomeSteps`.
- A round ends when the turn passes the place of the seat that began the match, also after that player has finished.
- `Play.AddEffect` keeps the stronger of two same effects: the longer one, or the shorter one when `Status.IsStrongerWhenShorter`, as for poison. `TurnsLeft` is `null` for an effect that does not end by itself, and it is not counted down.
- The roll for leaving the start base belongs to the player, so no pawn gets `extra_roll` for it. That effect always means a roll only for its pawn.
- `Status.CountsMoves`: speed, slowness and an extra roll count moves of the pawn by a roll, right after the pawn has moved. Change it to `false` to count turns.
- Poison and bleeding are the same `CapturesAtEnd` with another cause, but a 6 cures only poison.
- `Ability.IsOnlyBeforeRoll`: an `ACTIVE_TURN` ability, and Rage, because the turn in which it starts counts. Neither can be used before a roll that is meant for one pawn.
- The end of the last turn still counts down effects, so poison can capture a pawn before the places are settled.
- `GameState.Places` has the places of all seats once the match is over.
- A shield counts down after the other statuses, so it still protects from what ends in the same turn.
- A Phoenix captured on its own start tile is not reborn, because the capturer already stands there.
- Backstab can still aim at a Jester, because it does nothing to it.

Consequences of the rule of one pawn per tile, inferred by Claude:

- The Jester cannot leave the start base while an enemy stands on the start tile, because it cannot capture.
- Teleport swaps two allied pawns, so it never meets a third one.
- When a roll allows no move, using an `ACTIVE` ability closes that roll: no reroll and no move follow. A poisoned pawn that cannot move can still be cured after a 6.

## Tests

```
dotnet test Tests/GameRules.Tests
```

They cover every rule and ability with fixed numbers (`Characters.Pinned`), and play 10,000 random matches, and 2,000 more with the numbers from the balance file. After every action the matches check the state, the preview, that no event is hidden from anyone, and that the events alone rebuild the same board.
