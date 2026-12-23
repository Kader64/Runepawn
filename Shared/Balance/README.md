# Balance and descriptions of characters

[`characters.json`](characters.json) is the only place with the balance numbers, names and descriptions of pawns and commanders. The Loadout, GameRules and Bot modules on the server and App in the client build it in, so rebuild both after a change. The server does not start when the file contradicts itself. No test depends on the numbers, so a change of the balance needs no change in the code.

| Field | Meaning |
| --- | --- |
| `id` | Fixed name used in code and in asset files. Do not change it |
| `name`, `description` | Texts for the player in English (`en`) and Polish (`pl`) |
| `kind` | `Passive`: works on its own. `Active`: does not use the turn. `ActiveTurn`: used instead of the roll, ends the turn. For a commander only when it gives orders to pawns |
| `usesPerLife` | Uses of a pawn's ability until it is captured, which gives them all back. Leave out when there is no limit |
| `usesPerMatch` | The same for a commander, but the uses never come back |
| `cooldownTurns` | The ability is ready again this many of the owner's turns later. Leave out when there is no cooldown |
| `values` | Settings that belong only to this ability, listed below |
| `words` | Texts for the values that are words, used in descriptions |
| `starter` | What a new player owns, and their first loadout |

A description can show a value of its character: write its field in braces, e.g. `{poisonTurns}` or `{usesPerLife}`. The text then always agrees with the balance.

| Ability | Value | Meaning |
| --- | --- | --- |
| `scent` | `bonusSteps` | Tiles added to a move |
| `toxic_shot` | `poisonTurns` | Turns of the poisoned pawn's owner until it is captured |
| `backstab` | `sightRange` | How far an enemy sees the Assassin, in tiles |
| `eternal_flame` | `radius` | Tiles that burn on each side of Inferno, without its stacks |
| `eternal_flame` | `burningTurns` | Turns that an enemy may stay in the fire without a move |
| `soul_harvest` | `soulsFor2Players`, `soulsFor3Players`, `soulsFor4Players` | Souls of a full collection |
| `charge` | `stunTurns` | Turns that Cavalry loses after a charge that ends at a corner |
| `starvation` | `captures` | How many enemy pawns are captured: `"half"` (rounded up), `"all"`, or a number, e.g. `2` |
| `call_of_the_sea` | `range` | How far the Siren reaches in each direction, in tiles |
| `call_of_the_sea` | `pullSteps` | Tiles that a pawn is pulled each turn |
