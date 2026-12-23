# Balance and descriptions of characters

[`characters.json`](characters.json) is the only place with the balance numbers, names and descriptions of pawns and commanders. The Loadout and GameRules modules on the server and App in the client build it in, so rebuild both after a change. The server does not start when the file contradicts itself.

| Field | Meaning |
| --- | --- |
| `id` | Fixed name used in code and in asset files. Do not change it |
| `name`, `description` | Texts for the player in English (`en`) and Polish (`pl`) |
| `kind` | `Passive`: works on its own. `Active`: does not use the turn. `ActiveTurn`: used instead of the roll, ends the turn |
| `usesPerLife` | Uses of a pawn's ability until it is captured, which gives them all back. Leave out when there is no limit |
| `usesPerMatch` | The same for a commander, but the uses never come back |
| `cooldownTurns` | The ability is ready again this many of the owner's turns later. Leave out when there is no cooldown |
| `values` | Numbers that belong only to this ability, listed below |
| `starter` | What a new player owns, and their first loadout |

A description can show a number of its character: write its field in braces, e.g. `{poisonTurns}` or `{usesPerLife}`. The text then always agrees with the balance.

| Ability | Value | Meaning |
| --- | --- | --- |
| `scent` | `bonusSteps` | Tiles added to a move |
| `toxic_shot` | `poisonTurns` | Turns of the poisoned pawn's owner until it is captured |
| `backstab` | `sightRange` | How far an enemy sees the Assassin, in tiles |
