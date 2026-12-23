# Bot

Plays for a player who stopped responding. It implements `IBotPlayer`: it gets the state its player would see and the legal actions, and returns one of those actions. It keeps no state, so GameSession can call it for any number of matches at once.

## How it decides

1. Every legal action comes with a preview (`Destination`, `Captures`). The bot applies the preview to a copy of the state.
2. It scores the state before and after the action. The unit is one tile of progress. The score covers:
   - **home and progress:** tiles travelled, with a bonus for reaching Home,
   - **capture:** the progress the enemy loses, with a bonus,
   - **escape:** the chance that an enemy captures the pawn with its next roll,
   - **leaving the base:** a pawn in StartBase has a negative value,
   - **poison and own traps:** the chance that they capture a pawn,
   - **enemy abilities:** fire, the pull of a Siren, a charge, and a Famine about to enter home,
   - **stacks:** souls and tiles of fire are worth something to their owner.
3. The action with the highest gain wins. Actions within `SimilarScore` of it are drawn at random.

Rolling and ending the turn score zero. An ability must gain more than its cost, so limited uses are not wasted:

| Ability | When the bot uses it |
| --- | --- |
| Teleport | mostly to move a poisoned pawn closer to its home lane, because it costs the turn |
| Toxic Shot | after the roll, on an enemy with much to lose and little chance to reach its home lane |
| Place trap | when enemies approach the Trapper's tile |
| Backstab | when it takes the Assassin out of danger or sets up a capture |
| Charge | when it captures an enemy with something to lose |
| Oracle reroll | when no move is worth more than `Reroll` |

All numbers are in `BotWeights.cs`. The chances are estimates and not rules: they ignore, for example, the Scent bonus. What is allowed always comes from the list of legal actions.

## How it knows the pawns

`Playbook.cs` lists what the bot knows about each pawn type, put together from reusable parts:

| Part | Where | Answers |
| --- | --- | --- |
| `AbilityUse` | `AbilityUses/` | What the board looks like after the ability, when to use it, and how many turns it costs |
| `Threat` | `Risks/Threat.cs` | How dangerous the pawn's ability is to an enemy pawn |
| `Risk` | `Risks/Risk.cs` | How likely a pawn is lost in a way that does not depend on the enemy's type: a roll, poison, a known trap |
| `CannotCapture`, `IsImmune`, `StackWorth`, `CollectsStacks` | `PawnTraits` | Simple facts about the pawn |

A new pawn whose parts exist needs only an entry in `Playbook`. Without an entry the bot treats it as a pawn without an ability: it uses the ability only when nothing else is allowed. The view does not contain the balance numbers, so the `Assumed...` weights repeat them. An order of a commander needs an `AbilityUse` in the `Playbook` too; no commander gives orders yet. A different balance makes the bot's estimates worse, never its actions illegal.

## Contracts used

| Implements | Calls |
| --- | --- |
| `IBotPlayer` | none |

It reads `GameView`, `LegalAction`, `Board` and the ids from `Common`. It publishes and handles no events.

## Tests

```
dotnet test Tests/Bot.Tests
dotnet test Tests/Bot.Matches.Tests
```

`Bot.Tests` builds states and legal actions by hand, so it needs no other module. `Bot.Matches.Tests` plays 1,000 matches against a random player on the real GameRules, in a separate project so that the module can still be built and tested alone. The bot wins more than 80% of them.
