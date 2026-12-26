# Balance and descriptions of characters

[`characters.json`](characters.json) is the only place with the balance numbers, names and descriptions of pawns and commanders. The Loadout, GameRules and Bot modules on the server and App in the client build it in, so rebuild both after a change. The server does not start when the file contradicts itself. No test depends on the numbers, so a change of the balance needs no change in the code.

| Field | Meaning |
| --- | --- |
| `id` | Fixed name used in code and in asset files. Do not change it |
| `name`, `description` | Texts for the player in English (`en`) and Polish (`pl`) |
| `kind` | `Passive`: works on its own. `Active`: does not use the turn. `ActiveTurn`: used instead of the roll, ends the turn. `Home`: works on its own, but only when the pawn enters home or stands in it. For a commander only when it gives orders to pawns |
| `usesPerLife` | Uses of a pawn's ability until it is captured, which gives them all back. Leave out when there is no limit |
| `usesPerMatch` | The same for a commander, but the uses never come back |
| `cooldownTurns` | The ability is ready again this many of the owner's turns later. For a pawn also a number for each number of players: `{ "2": 5, "3": 4, "4": 3 }`. Leave out when there is no cooldown |
| `values` | Settings that belong only to this ability, listed below |
| `words` | Texts for the values that are words, used in descriptions |
| `rules` | Rules for every player: `sureSixAfterTurns`, the turns without a pawn on the board before a guaranteed 6, and the [pace of a match](#pace-of-a-match) |
| `effects` | Numbers of shared effects, the same for every character: `speedSteps` and `slowSteps`, the tiles that speed adds and slowness takes. See the [effect dictionary](../../Docs/effect-dictionary.md) |
| `sets` | Themed sets of 4 pawns, in the order to show them. `color` is the color in the interface, `pawns` are the ones in the game, and `coming` has the names of those that will join later. Places without a name are left out. A pawn is in one set at most, and sets change nothing in a match |
| `starter` | What a new player owns, and their first loadout |

A description can show a value of its character: write its field in braces, e.g. `{poisonTurns}` or `{usesPerLife}`. Fields of `effects` work in every description. The text then always agrees with the balance.

## Descriptions

Every description has the same scheme, one part per line (`\n`):

1. One short sentence that says what the ability does. It is the only line on the pawn card and in the match, so it has to make sense alone.
2. Lines with `- `: the exact rules, one per line, as short as possible. Leave out what follows from the general rules of the game. The number of uses and the end of the turn are shown by the card itself.
3. At most one line with `> `: what a keyword means, only when it is not obvious.

Keywords such as `**Line of Sight**` stand between `**` and are shown in gold. Numbers become bold by themselves. The loadout shows parts 2 and 3 after a touch of "Details".

## Pace of a match

These numbers are under `rules` in `characters.json`. All count the turns of each player.

| Field | Meaning |
| --- | --- |
| `turnLimitFor2Players` | The match ends after this many turns in 1v1 |
| `turnLimitForMorePlayers` | The same with 3 or 4 players |

Leave a line out to turn the rule off for good. To turn it off only for a comparison, use the [switch of the server](../../Server/Host/README.md#comparing-matches-without-a-rule). After a change only the server has to be rebuilt, with `docker compose up --build`: the client gets these numbers from it. Matches in progress end with a restart. [Simulate](../../Docs/simulation.md) the change to see how long matches will take.

## Values

| Ability | Value | Meaning |
| --- | --- | --- |
| `scent` | `bonusSteps` | Tiles added to a move |
| `toxic_shot` | `poisonTurns` | Turns of the poisoned pawn's owner until it is captured |
| `backstab` | `sightRange` | How far an enemy sees the Assassin, in tiles |
| `backstab` | `slowMoves` | Next moves of that enemy that are shorter |
| `eternal_flame` | `fireTurnsFor2Players`, `fireTurnsFor3Players`, `fireTurnsFor4Players` | Turns that a tile left by Inferno burns |
| `soul_harvest` | `soulsFor2Players`, `soulsFor3Players`, `soulsFor4Players` | Souls of a full collection |
| `charge` | `stunTurns` | Turns that Cavalry loses after a charge that ends at a corner |
| `starvation` | `captures` | How many enemy pawns are captured: `"half"` (rounded up), `"all"`, or a number, e.g. `2` |
| `call_of_the_sea` | `range` | How far the Siren reaches in each direction, in tiles |
| `call_of_the_sea` | `pullSteps` | Tiles that a pawn is pulled each turn |
| `call_of_the_sea` | `slowMoves` | Next moves of a pulled pawn that are shorter |
| `rage` | `extraRolls` | Moves of the Berserker that give an extra roll |
| `rage` | `bleedingTurns` | Turns until the bleeding captures the Berserker, with the one in which it starts |
| `snowball` | `stunTurns` | Turns that the hit pawn loses |
| `rebirth` | `chance` | Chance to be reborn without stacks, in percent |
| `rebirth` | `chancePerStack` | What every captured enemy adds, in percent |
| `brew` | `shieldTurns` | Rounds that the shield from a potion lasts |
| `rune_of_protection` | `shieldTurns` | Rounds that the shield lasts |
| `cannonball` | `sightRange` | How far the Cannoneer sees, in tiles |
| `cannonball` | `pushSteps` | Tiles that the enemy goes back |
| `cannonball` | `stunTurns` | Turns that the hit pawn loses |
| `grappling_hook` | `range` | How far the Boatswain reaches in each direction, in tiles |
| `forward_order` | `speedPower` | Power of the speed: how many times `effects.speedSteps` the pawn goes further |
| `forward_order` | `speedMoves` | Next moves of the pawn that are longer |

| Commander | Value | Meaning |
| --- | --- | --- |
| `herald` | `sureSixAfterTurns` | Replaces the number from `rules` for this player. `0`: the first roll is already a 6 |

## Shop and rewards

[`economy.json`](economy.json) has all prices and rewards. The Economy module on the server builds it in, so rebuild the server after a change. The client gets the prices from the server. Crowns are the normal currency and Runes the premium one.

| Field | Meaning |
| --- | --- |
| `newPlayer` | What a new account starts with |
| `prices` | Price of a pawn or commander in each currency. The player pays one of them. An item without a price is not sold |
| `shop.giftCrowns` | Daily gift |
| `shop.cheaperPawnsPerDay`, `cheaperPawnPercent` | How many pawns are cheaper each day, and by how much. Only in Crowns |
| `shop.wholeSetPercent` | How much cheaper the missing pawns of a set are when bought together in Runes |
| `shop.completeSetRunes` | Runes for a complete set, once |
| `matches.crownsByPlace` | Crowns for the first, second... place in a match of 2, 3 or 4 players |
| `matches.pointsByPlace` | Level points from the first place to the last, for matches of 2, 3 and 4 players |
| `matches.firstWinCrowns` | Added for the first win of a day against players |
| `matches.againstBots` | The same for matches against bots and with friends. Only `rewardedPerDay` of them pay each day |
| `levels.firstLevelPoints`, `morePointsPerLevel` | Points that level 1 takes, and how many more each next level takes |
| `levels.crowns`, `runes` | Reward for a new level. `crownsForLevel` replaces the Crowns for single levels |

## Matchmaking

[`matchmaking.json`](matchmaking.json) has the times of the Matchmaking module on the server. The client has its own copy of the first one, `MatchSearch.OfferAfter`, for the offer of a bot in 1v1.

| Field | Meaning |
| --- | --- |
| `startNowAfterSeconds` | When those who wait for 1v1v1v1 can start without the missing players |
| `botsJoinAfterSeconds` | When bots take the free places |
| `roomPlaceKeptMinutes` | How long a player without a connection keeps the place in a room of friends |

## Penalty for leaving

[`leave-penalty.json`](leave-penalty.json) says how long a player who left a match cannot search for the next one. The Matchmaking module builds it in, so rebuild the server after a change. The new numbers also apply to earlier leaves.

| Field | Meaning |
| --- | --- |
| `windowHours` | Only leaves from this many last hours count |
| `blockMinutes` | Block after the 1st, 2nd, 3rd... leave. The last number also applies to all further ones |
