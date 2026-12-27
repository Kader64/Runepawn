# Runepawn: project description and module requirements

As of December 24, 2026. This file is the only current version of the description.

## Goal and MVP scope

Runepawn is a multiplayer mobile game for Android (iOS later) that combines Ludo rules with strategy. Every pawn has its own ability, and before a match the player builds a loadout: 4 pawns and a commander. Abilities and decisions should matter more than the dice roll alone.

**In the MVP:**

- loading screen and guest login,
- home screen with a Play button and Clash Royale style navigation: a bottom bar with four tabs (shop, loadout, battle, settings), swiped with a finger,
- loadout: browsing and choosing pawns and the commander,
- matchmaking that can be cancelled,
- online matches with reconnection: 1v1, 1v1v1v1, one player against 1 to 3 bots, and a room with a code for up to 4 friends and bots,
- a simple bot that replaces an inactive player,
- pawn sets, two currencies, player levels and prices on the server, a set filter in the loadout and a shop,
- settings: volume, language (English by default, Polish), log out.

**After the MVP:** payments with real money, Google and email login, Fame ranking, profiles of other players, more modes, match modifiers, more pawns and commanders, notifications, iOS.

**Planned later: Windows release.** The game will be released for Windows alongside Android. This needs landscape versions of every screen and mouse input. Until then only portrait phone screens are built.

**Style:** colorful 3D fantasy, portrait screen, angled camera. Characters, icons, layout and colors are original. Copying Clash Royale assets or its look is not allowed. The rules for spacing, colors, text and icons are in [ui-style.md](ui-style.md).

## Glossary

| Term | Name in code | Meaning |
| --- | --- | --- |
| Start base | `StartBase` | Where pawns wait off the board |
| Start tile | `StartTile` | The tile a pawn enters when it leaves the start base |
| Track | `Track` | The 40 shared board tiles |
| Home | `Home` | The four tiles where a player's pawns finish |
| Round | `Round` | One turn of every player who has not finished |
| Capture | `Capture` | The pawn returns to its start base |
| Loadout | `Loadout` | 4 pawns and a commander |
| Commander | `Commander` | An effect for the whole player |
| Set | `PawnSet` | 4 pawns with a common theme. It has no effect in a match |
| Crowns, Runes | `Currency` | The normal and the premium currency. Both are earned in the game, and nothing is sold for real money |

Effects that pawns and players can have, e.g. stunned or shielded, are in the [effect dictionary](effect-dictionary.md).

## Game rules

The first player to bring all 4 pawns home wins. With 3 or 4 players the match goes on for the other places and ends when only one player still has pawns on the way. Every match also has a [turn limit](#pace-and-turn-limit). A player who has finished has no more turns and may leave without waiting for the end.

### Board

- Cross-shaped board: 40 track tiles indexed 0–39, movement is clockwise. The four corner cells of the middle 3x3 square belong to the track, so pawns turn through them instead of moving diagonally.
- In 1v1 the start tiles are 0 and 20, so the players sit opposite each other. Four players start on 0, 10, 20 and 30. Three players, which is one against two bots, start on 0, 10 and 20, and one side stays empty. The board has the same size for every number of players.
- A pawn travels 39 track tiles, counting its start tile, then enters home. It can be captured on every one of them.
- Entering home needs no exact roll. A pawn goes straight from its last track tile into home, and the rest of the roll is lost.
- Home is the four tiles in the colour of the player in the middle of the board. Every pawn takes the farthest free one and stays there. Four pawns fill it, and the player wins.

### Turn flow

1. The server draws who starts. The turn then goes around the board clockwise and skips players who have finished.
2. Before rolling, the player may use abilities. `ACTIVE_TURN` ends the turn, `ACTIVE` does not consume it.
3. The player rolls the die (1–6) and chooses a pawn to move.
4. Leaving the start base requires a 6. After leaving, the player gets an extra roll for any pawn, so it is not an effect of the one that left. A 6 used for a normal move does not give one. Instead of the extra roll, the player may use an `ACTIVE_TURN` ability, which ends the turn.
5. A pawn that has just left the base cannot use an active ability until the end of the turn. Its passive ability works at once.
6. After moving, or after a roll that allows no move, the player may still use `ACTIVE` abilities, then ends the turn. `ACTIVE_TURN` abilities can only be used before a roll.
7. The turn passes automatically only when the player can neither move a pawn nor use an ability.

### Guaranteed 6

A player without a pawn on the board, which means on the track, rolls a sure 6 after 3 turns in which no pawn left the start base. The count starts at the beginning of the match and again every time the last pawn leaves the board. The die has a special effect, and the roll button says how many turns are left. A guaranteed 6 cannot be repeated by a commander. The number of turns is `rules.sureSixAfterTurns` in the balance file.

### Pace and turn limit

- A round is one turn of every player who has not finished. A turn lost to a stun counts too, and an extra roll belongs to the same turn.
- **Turn limit:** the match ends after 60 rounds in 1v1 and after 75 with 3 or 4 players, when everyone has had the last turn. Players who have finished keep their places. The others are placed by:
  1. more pawns in home,
  2. fewer tiles left for the other pawns together, where a pawn in the start base counts as 40,
  3. more captured enemy pawns,
  4. the later place in the order of turns, because the first turn is an advantage.
- A player who left the match is still last.
- Both numbers are under `rules` in [`characters.json`](../Shared/Balance/README.md#pace-of-a-match). The client gets them from the server.

### Capturing

- Only one pawn may stand on a tile. Home is the exception and holds all 4 of a player's pawns. A pawn that ends its move on an opponent's tile captures the pawn there.
- A start tile protects nobody. An opponent may stand on it, and a pawn that leaves its start base captures them there.
- There is no capturing in home.
- A pawn cannot end its move on a tile taken by an allied pawn. A pawn also cannot leave the start base while an ally stands on the start tile. Pawns do not block the way and can be jumped over.
- A captured pawn starts from the beginning: it loses its effects and stacks, gets all its ability uses back, and its cooldown ends.

### Time and inactivity

- A turn lasts 15 s. Every action of the player, such as a roll, a move or an ability, starts this time again.
- When time runs out, the server rolls and moves the most advanced pawn that can move.
- After a turn with no action, the player sees a warning with a 30 s countdown. The game continues meanwhile.
- After 30 s the player is disconnected: the bot takes control, the opponent is informed, and the player sees a window with a button to return.
- From then on the player has 2 minutes to return. The opponents see "Bot" and the time left instead of the name. Every absence gives the whole 2 minutes again.
- After 2 minutes the player is out of the match, exactly as if they had left it: see [Leaving a match](#leaving-a-match). On returning to the game the player is taken to the menu, which counts down the penalty. A match against bots ends, without a penalty.
- The player can return and regain control during that time. During the warning, touching the screen anywhere is enough.
- A player who has not returned before the end of the match gets no reward, also when the bot wins it for them.

### Leaving a match

- A player can leave a running match at any time and cannot return to it.
- In 1v1 the opponent wins. In a match of four, the bot plays on with the pawns of the player who left, and that player takes the last place, wherever the bot brings the pawns. The match ends at once when only one of the players who stayed still has pawns on the way and somebody else has already finished.
- When everybody else has left and nobody has finished, the last player has won. A window lets them take the win now or play on against the bots, which changes neither the result nor the reward. The menu opens the same window later. If they stop playing, the match ends with their win after the usual warning.
- A match against bots ends when the player leaves.
- Leaving blocks the search for the next match: 2 minutes for the first time, 10 for the second, 30 for the third and 2 hours for every further one, counting the leaves of the last 24 hours.
- There is no penalty for leaving after bringing all pawns home, for leaving a match against bots, or for leaving one with friends. A disconnected player gets none if they return before the end of the match.

### Targets of abilities

A player can aim an ability only at pawns on the track. Pawns in the start base and in home cannot be chosen. This holds for every ability, also the future ones.

### Effect duration

An effect is counted in turns of the owner of the affected pawn. The counter decreases at the end of that player's turn. Speed, slowness and an extra roll are counted in moves of the pawn instead, so they wait until it moves. An effect without an end lasts until the pawn is captured or enters home. When a pawn gets an effect that it already has, the stronger one stays: the longer one, but the shorter one of two poisons or bleedings. Effects are shared: any character can use any of them, and each works, looks and is colored the same everywhere. The [effect dictionary](effect-dictionary.md) lists them all.

## Pawns and commanders

The game has 21 pawns and two commanders. The “Clarification” column completes the original ability descriptions.

| Pawn | Ability | Type | Uses per life | Effect | Clarification |
| --- | --- | --- | --- | --- | --- |
| Wolf | Scent | PASSIVE | unlimited | +1 movement when the nearest pawn ahead of it is an enemy | Line of sight has no distance limit and covers the whole lap, also past its own home. The bonus always applies |
| Jester | Fool's Immunity | PASSIVE | unlimited | Immune to all enemy abilities, cannot capture | Can be captured by a normal move, but not by a charge. Cannot move onto a tile with an enemy, also when leaving the start base. Traps do not trigger on it and stay on the board. Toxic Shot cannot target it |
| Wizard | Teleport | ACTIVE_TURN | 2 | Swaps places with an allied pawn | Both pawns must be on the track. The swap is allowed even though the target tile is taken by the ally (not confirmed by Kader) |
| Poisoner | Toxic Shot | ACTIVE | 1 | Poisons an enemy pawn; after 6 turns it is captured | The target must be on the track and cannot be a Jester. After rolling a 6, its owner may cure the pawn instead of moving, which ends the turn. Entering home removes the poison |
| Trapper | Place trap | ACTIVE | 3 | Places a trap on its tile, visible to all players; an enemy that enters it is captured and the Trapper regains a use | Triggers when an enemy ends up on the tile, by a dice move, Teleport, Backstab, a charge or a pull. If the Trapper still stands there, the enemy is captured and the Trapper is safe. Cannot be placed on a start tile or on a tile with another trap of the same player. Disappears when the Trapper is captured or enters home |
| Assassin | Backstab | ACTIVE | 1 | When the Assassin is in an enemy's line of sight within 3 tiles, it can teleport to the tile directly behind that enemy, which is **slowed** for 1 move | The enemy's line of sight counts, not the Assassin's. The tile 1 behind the enemy must be free, otherwise the ability cannot be used. It also cannot be used if the Assassin would land before its own start tile. Does not consume the turn. The teleport itself does not capture. A Jester is not slowed |
| Inferno | Fire Trail (`eternal_flame` in code) | PASSIVE | unlimited | After every move by a roll leaves **fire** on the track tile where it stood. The fire burns for 5, 4 or 3 turns in a match of 2, 3 or 4 players and captures every enemy that stops on it | Counted in turns of its owner, so every opponent has as many turns with it. Capturing does not put it out. Passing it is safe. The Jester and shielded pawns may stop there. No fire on start tiles. All its fires go out when Inferno is captured or enters home |
| Soul Collector | Soul Harvest | PASSIVE | unlimited | Every captured pawn gives a soul. 3, 5 or 7 souls in a match of 2, 3 or 4 players turn into an **extra roll** without an end | Counts pawns of all players, while the Soul Collector is on the board. The extra roll can be used only by the Soul Collector, once per turn, and not traded for an `ACTIVE_TURN` ability. It collects no more souls then. Both stay until it is captured |
| Cavalry (`chivalry` in code) | Charge! | ACTIVE_TURN | 1 | Runs to the nearest pawn or the next corner of the track. It captures an enemy and stops on its tile. At a corner it is **stunned** for 1 turn | Stops right before an ally or a Jester, without a stun. Cannot be used when such a pawn stands directly ahead. The last track tile before home works like a corner. Only a trap on the final tile works |
| Famine | Starvation | HOME | unlimited | When it enters its own home, it captures half of the enemy pawns on the track, rounded up, starting with the most advanced | The Jester is not counted. The balance file can change half to a number or to all |
| Siren | Call of the Sea | PASSIVE | unlimited | At the start of its owner's turn pulls enemy pawns within 4 tiles by 1 tile towards itself, also backwards, and **slows** those that it pulled for 1 move. A pawn that reaches the Siren is captured | So after the Siren moves, the enemy has a whole turn to get away. A pawn stays when the next tile is taken or when it would leave its path. Traps work on pulled pawns |
| Berserker | Rage | ACTIVE | 1 | Gives itself an **extra roll** for 3 moves and **bleeding** for 3 turns | Only before the roll, because the current turn counts. The extra roll comes once per turn, only for the Berserker. When the bleeding ends on the track, the Berserker is captured. Only a shield and home save it, a 6 does not cure bleeding |
| Snowman | Snowball | ACTIVE | cooldown 5, 4 or 3 in a match of 2, 3 or 4 players | **Stuns** any enemy pawn on the track for 1 turn | No distance limit. Cannot target a Jester |
| Phoenix | Rebirth | PASSIVE | unlimited | When captured, has a 25% chance to return at once to its own start tile. Every enemy it captured in this life adds 25%, up to 100% | Drawn right after the capture. A taken start tile means no return, also when the capturer stands there. Every capture of the Phoenix clears its stacks |
| Alchemist | Brew | ACTIVE | cooldown 3 | Draws one of three potions for the next pawn that its owner moves: **speed**, **shield** for 1 turn or **renewal**, which ends a cooldown | Works on any own pawn. Leaving the start base does not use a potion up. Potions wait as long as needed, and the next move uses all of them, also a renewal by a pawn without a cooldown |
| Shaman | Ancestral Spirits | PASSIVE | unlimited | When an opponent captures another of its owner's pawns, the next pawn the owner moves gets **speed** | Only while the Shaman is on the board. Speed does not add up. Leaving the start base does not use it up |
| Chronomancer | Turn Back Time | ACTIVE | 1 | Sends an enemy pawn on the track back to the tile where it stood before its last move | No distance limit. The last move is the one that its own player made: by a roll, a charge or a teleport, and of two moves in a turn the second one. Pulls and pushes do not count. The tile must be free and behind the pawn. A pawn that has not moved since it left the start base cannot be chosen, and the same move cannot be turned back twice. Does not capture, but can push into a trap or fire. Cannot target a Jester |
| Warden (`runemage` in the code) | Rune of Protection | ACTIVE | cooldown 7 | Gives a **shield** for 2 turns to any own pawn on the track, also to itself | No distance limit. The turn in which it is given does not count, so it holds for 2 rounds of the opponents. A pawn whose shield already lasts as long cannot be chosen |
| Cannoneer | Cannonball | ACTIVE_TURN | cooldown 3 | Hits an enemy in its line of sight within 6 tiles: moves it back 2 tiles and **stuns** it for 1 turn | The Cannoneer stays where it is. An enemy whose tile is taken or before its start tile stays too, and is still stunned. Does not capture, but the enemy can end up in a trap or fire. A shield does not stop it. Cannot target a Jester |
| Boatswain | Grappling Hook | ACTIVE | cooldown 3, 2 or 1 in a match of 2, 3 or 4 players | Pulls the nearest enemy within 5 tiles ahead or behind to its other side: from the front 1 tile behind the Boatswain, from behind 1 tile ahead. When that tile is taken, the enemy is captured | Another pawn in between blocks the hook. Traps and fire work on the pulled pawn. It cannot be pulled before its start tile or past its last track tile. A shielded enemy can be pulled only to a free tile. Cannot target a Jester |
| Captain | Order: Forward! | ACTIVE | 2 | Gives any own pawn on the track, also itself, **speed x3** for its next move and **renewal**, which ends its cooldown | No distance limit. The speed waits until that pawn moves, and can also be given after the roll. It does not add up with other speed, the stronger one works. A pawn that would gain neither speed nor renewal cannot be chosen |

**Things on the board:** a tile has room for one. A new trap or fire replaces the one that lies there, whoever left it, and the old one is lost. Future things follow the same rule.

**Common rules:** every ability also works on a pawn that stands on a start tile. While a pawn is stunned, neither its passive nor its active ability works: e.g. a Siren pulls nobody and a captured Phoenix does not return. A pawn in the start base or in home is turned off: neither its passive nor its active ability works. The only exception is the kind **In home** (`HOME`), which works only there: when the pawn enters home, or as long as it stands in it. So far only the Famine has one. Line of sight runs forward along the track from the pawn that is looking and ends at the first pawn in range. A pawn standing in between hides those behind it.

**Limits of use:** an ability is always on (passive), works in home, has a number of uses per life that come back when the pawn is captured, or has a cooldown in the owner's turns, which may depend on the number of players and also ends when the pawn is captured. Uses and a cooldown can be combined. A commander has uses per match, a cooldown or both.

**Balance and texts:** numbers, names and descriptions of all characters are in one file, `Shared/Balance/characters.json`.

**Oracle:** lets the player repeat a dice roll before choosing a move, with a cooldown of 3 turns. The second result is always different from the first, each of the other five with the same chance, and it is final. After a roll with no possible move, using an `ACTIVE` ability closes that roll, so it can no longer be repeated (not confirmed by Kader).

**Herald (Herold in Polish):** passive. Every first roll of a turn is a guaranteed 6 while the player has no pawns on the board, also at the start of the match.

## Sets, shop and progress

| Set | Pawns | Coming later |
| --- | --- | --- |
| Mythical Creatures | Snowman, Siren, Inferno, Phoenix | |
| Barbarian Clan | Wolf, Berserker, Shaman | one pawn without a name |
| Circle of Mages | Wizard, Alchemist, Chronomancer, Warden | |
| Royal Court | Poisoner, Jester, Assassin, Cavalry | |
| Heralds of Doom | Famine, Soul Collector | two pawns without a name |
| Pirate Crew | Trapper, Cannoneer, Boatswain, Captain | |

- A pawn or commander costs Crowns or Runes, whichever the player chooses. Each day two pawns are cheaper in Crowns and there is a small gift. The missing pawns of a set are cheaper together in Runes, and a complete set gives Runes.
- Matches give Crowns and level points by place. The first win of the day and every new level give more. Matches against bots or with friends give little, and only the first five a day, both kinds together. A player who forfeits a match, or for whom the bot plays at its end, gets nothing.
- All numbers are in `Shared/Balance/economy.json`.
- A new player starts with Wolf, Wizard, Snowman, Poisoner and Oracle. Accounts from before the shop keep everything they own.

## Architecture and module rules

Modules know only the shared contracts, never each other. The server alone decides rolls, rules and results; the client sends intents and displays events.

**Technologies:** Godot 4.8 with C# (no GDScript), ASP.NET Core on .NET 10, SignalR in matches and matchmaking, REST outside matches, PostgreSQL, Blender.

```
Client/     Godot project: App/, Modules/<Name>/ and Assets/ (.glb exports)
Server/     Host/ and Modules/<Name>/ (separate project per module)
Shared/     Contracts/ (interfaces, DTOs, events, identifiers)
Assets/     .blend sources
Tests/      module, architecture and end-to-end tests
Docs/       project description and requirements
```

### Independence rules

1. A module references only `Shared/Contracts` and external libraries. Client modules may also use the shared components in `Client/Ui`, which know only the contracts and hold no logic of any module.
2. A request for a result goes through a contract interface; information about a fact goes through an event.
3. Only `Server/Host` and `Client/App` know the implementations and connect them.
4. `Contracts` contains no logic. A change that several modules use gets its own pull request, before the modules change. When only one module uses it, it goes in the pull request of that module.
5. Each module has its own database schema. It does not read another module's tables and has no foreign keys to them.
6. A module can be built and tested alone, with fakes in place of other modules.
7. An architecture test fails the build when a module references another module.

### Game security

- The server validates every action and rejects those that are not allowed.
- A player is sent only what the rules let them see. Nothing on the board is hidden now.
- The rules engine is deterministic: it receives rolls from outside, so a match can be replayed in a test.
- Actions carry a sequence number so that a repeated message is not executed twice.
- Logins are limited for each address, so nobody can flood the server with accounts.
- Before a public release the server needs HTTPS. The test server speaks plain HTTP.

### Git

- `main` is production, `develop` is the stable development version.
- Each module is built on `features/<module>` and reaches `develop` through a pull request.
- A branch is deleted once its pull request is merged. `main` and `develop` stay.
- GitHub runs only the tests that a pull request to `develop` needs: fast tests of the changed modules, and the long ones for large changes and releases. The rules are in [Tests](../Tests/README.md).
- Claude may open and merge pull requests to `develop` when the checks pass, and asks Kader when something is unclear. Only Kader approves changes to `main`.
- Every change that players notice adds its entry to [CHANGELOG.md](../CHANGELOG.md) in the same pull request, under the next version.

## Module requirements

The game is divided into 16 modules. Contracts and the Host and App skeletons come first, because the rest depends on them. The remaining modules can then be built in parallel.

Every module is done when it builds without other modules, its tests pass, the architecture test passes, and a short README describes the contracts it uses.

### Foundation

**1. Contracts** (`features/contracts`)

- Identifiers, DTOs, events, error codes and interfaces of all modules.
- REST and SignalR messages with a version number.
- Done when every message passes a JSON write and read test.

**2. Host** (`features/server-host`)

- Starts the server, connects modules, exposes REST and SignalR, validates JWTs.
- Docker Compose with PostgreSQL, logs and a `/health` address.
- Done when the server starts with one command and a request without a token is rejected.

**3. App** (`features/client-app`)

- Starts the client, connects modules, switches screens, provides the event bus, shared UI theme and PL/EN texts.
- The first step is a trial Android export with a SignalR connection, to find problems early.
- Done when the APK connects to the server on a real phone.

### Server

**4. Identity** (`features/identity`)

- Creates guest accounts, issues and refreshes JWTs, logs out.
- The device secret is stored in the database only as a hash.
- Done when a guest returns to the same account after a restart and an expired token does not work.

**5. Loadout** (`features/loadout`)

- Catalog of pawns, their sets and commanders, owned items, three saved loadouts. The active one plays in a match.
- A new player gets four pawns, a commander and a ready loadout of them. The others are bought in the shop. A match needs 4 different pawns and a commander.
- An incomplete loadout is saved too, but it blocks the start of every match, also against bots.
- Done when a match cannot start with an incomplete loadout, and one with a pawn the player does not own is rejected.

**6. Matchmaking** (`features/matchmaking`)

- Separate queues for 1v1 and 1v1v1v1, ordered by request time. Those who wait for four players see who is already there. A match against bots starts at once.
- When 2 or 3 players have waited for 1v1v1v1 for 10 s, they can start without the missing ones, once all of them agree. Two then play a normal 1v1. After 30 s bots take the free places, and a player who is still alone plays a match against bots, with its rewards.
- After 10 s without an opponent in 1v1 the client offers a match with a bot.
- Rooms for friends: a code of 6 characters, 4 places, and bots in as many of the free places as the owner wants. A match needs the owner and at least one more player or bot. The owner also removes players and starts when everyone is ready. Any change of who plays takes the readiness back. When the owner leaves, the one who joined first takes over. A player who loses the connection keeps the place for 5 minutes. The room stays open after the match. The block after leaving a match does not apply here. The times are in `Shared/Balance/matchmaking.json`.
- The search lasts until an opponent is found, the player cancels, or an error occurs, which the player is told about.
- Publishes the `MatchFound` event after pairing.
- Blocks the search for a while after the player leaves a match. The times are in `Shared/Balance/leave-penalty.json`.
- Done when a player cannot be in two matches at once and disconnecting removes them from the queue.

**7. GameRules** (`features/game-rules`)

- A pure rules engine: state and action in, new state and events out. No network, database or clock.
- Returns the list of allowed actions. Abilities are put together from reusable parts.
- Done when tests cover every rule and ability, and 10,000 random matches finish without an invalid state.

**8. GameSession** (`features/game-session`)

- Runs the match: action order, rolls, turn time, inactivity, reconnection, saving the result.
- Sends each player only what they are allowed to see. Calls the rules and the bot through interfaces.
- Done when a full match between two test clients ends with a result, also after a disconnect and return.

**9. Bot** (`features/bot`)

- Plays for an absent player and for every bot of a match against bots.
- Chooses one of the allowed actions by weights: home, capture, escape, leaving the base, progress. Similar scores are settled at random.
- Sees only what the player would see.
- Done when it always returns an allowed action and wins more often than random players over 1,000 matches of 2, 3 and 4 players.

**16. Economy** (`Server/Modules/Economy`)

- Currencies, player levels, offers of the shop, purchases and rewards for matches.
- Done when nothing can be bought twice or below its price, a paid item always reaches the player, and a match pays once.

**17. Statistics** (`Server/Modules/Statistics`)

- Matches of every player and what the profile shows from them.
- Done when a match counts once, a forfeited one is lost, and the matches from before the module are there.

### Client

**10. Network** (`features/client-network`)

- REST and SignalR client, token attachment, reconnection, turning messages into events.
- Done when, after losing the network, it returns to the match by itself and fetches the current state.

**11. Menu** (`features/client-menu`)

- Loading with a progress bar, guest entry, home screen, bottom bar, search with a timer and cancel (after 60 s, a note that the search is taking longer than usual), settings and sound.
- Done when the whole path from launch to a found match works on fakes, also when the server fails.

**12. LoadoutView** (`features/client-loadout`)

- Grid of pawns and commanders, filters by ability type and by set, prices of missing pawns, details, building three loadouts and switching between them.
- Done when a removed pawn or commander leaves an empty place and the layout works on 16:9 and 20:9 screens.

**13. MatchView** (`features/client-match`)

- 3D board, player banner, screen with the players and who starts, die, highlighted allowed moves, ability buttons, timer, inactivity warning, result.
- Plays server events in order and does not compute the rules itself.
- Done when a recorded match plays back correctly without a server.

**17. ShopView** (`Client/Modules/ShopView`)

- Today's offers and gift, sets with their pawns and the price of the whole set, commanders, balances, the purchase window and the page with new pawns.
- Done when a purchase needs two touches, nothing is bought at a price that was not shown, and the layout works on 16:9 and 20:9 screens.

**18. ProfileView** (`Client/Modules/ProfileView`)

- The player's own name, level, collection, statistics of every mode, favorite characters and last matches. The name can be changed.
- Done when a player without a match and one with millions of pawns both see a whole screen, and a refused name says why.

### Assets

**14. Models** (`features/assets-models`)

- The foot of a pawn, a smooth stone with a plain gold ring, is the same for every pawn in every set. A new set changes only the clothes above it.
- One pawn base per set and a head for every pawn, all with the same attachment point. Also the board, die and commander.
- `.blend` sources in `Assets/` and `.glb` exports in `Client/Assets/`, player color changed through the material.
- Done when every head fits the base without adjustments and is recognizable in the game view.

**15. Effects** (`features/assets-effects`)

- Effects for moving, capturing, leaving the base, entering home and the abilities, plus sounds.
- Done when every effect works as a separate scene and has a fixed name from the contracts.

## Organizational decisions

- Runepawn is a working name until it is checked before release. The repository and folder are still called Ludo.
- A loadout has 4 different pawns, no duplicates.
- A new player has four pawns and one commander, and unlocks the others in the shop.
- The server initially runs in Docker on Kader's computer. The final hosting will be chosen later.
- Documentation is written in English.
