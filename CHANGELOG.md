# Patch notes

What players notice in each version, newest first. Every such change adds its line to **Next version** in the same pull request. On release that section gets the version number and date.

## 1.1.0 (2026-12-26)

The app and the server have to be updated together.

- Two new effects. **Slowed:** the pawn's next move is 1 tile shorter, and after a 1 it cannot move. **Bleeding** captures the pawn when it ends, like poison, but a 6 does not cure it. Only a shield or home saves the pawn.
- Speed is 1 tile instead of 2 everywhere.
- An extra roll, speed and slowness wait until the pawn moves. Moving another pawn no longer uses them up.
- The rage of the Berserker is now an extra roll for 3 moves and bleeding for 3 turns.
- The Siren also slows the pawns that she pulls for 1 move, but reaches 4 tiles instead of 5.
- The Assassin also slows the enemy behind which it jumps for 1 move.
- The fire of Inferno burns for 5 turns with 2 players, 4 with 3 and 3 with 4, instead of always 3.
- The Cannoneer no longer moves back after a shot.
- The Chronomancer sends an enemy back to the tile where it stood before its last move, instead of 3 tiles.
- A new pawn, the Captain, completes the Pirate Crew. Twice in its life its order gives any of your pawns on the track Speed x3, so its next move is 3 tiles longer, and Renewal, which ends its cooldown. It costs 1000 Crowns or 100 Runes.
- Speed can have a power now. Without a number it is 1 tile, and x3 on the icon means 3 tiles.
- In **Play with friends** you can also start alone with bots. One other player or one bot is enough.
- The profile is shorter: the section "On the board" is gone.
- The buttons to go back and to leave a room stand in line with the title, and the button that changes the name in line with the picture.
- The Poisoner no longer has potions at its ears.
- No souls fly around the head of the Soul Collector any more.
- The Runemage is now called the Warden, because it protects your pawns. It wears a small shield in its hair instead of the rune stones.

## 1.0.0 (2026-12-26)

The app and the server have to be updated together.

- A new mode, **Play with friends**. Create a room and send its code, or join a room with a code. Bots can take the free places. The owner starts when everyone is ready, and after the match you are all back in the room. These matches pay like matches with bots, have no penalty for leaving and their own statistics.
- In 1v1v1v1 you can start after 10 seconds with those who already wait, when all of them agree. After 30 seconds bots take the free places.
- When nobody has come for a duel after 10 seconds, you can play with a bot instead.
- The board is smaller: 40 tiles instead of 48, the same for 2, 3 and 4 players. The start tiles are 10 tiles apart with 3 and 4 players, and 20 with 2.
- The safe last stretch before home is gone. The four coloured tiles are home itself now: a pawn goes there straight from the track, takes the farthest free tile, gets smaller and stays. Until then it can be captured. The first player with four pawns there wins.
- A pawn in home is turned off: its abilities do not work any more.
- A new kind of ability, **In home**, with a tower as its icon and a filter in the collection. Famine is the first pawn that has it: it captures enemies when it enters home, as before.
- The die no longer counts twice after 30 turns. A match still ends after 60 turns with 2 players and 75 with 3 or 4.
- A captured pawn starts from the beginning. It loses its stacks, gets all uses of its ability back, and now its cooldown ends too.
- The Boatswain has no limit of uses. The Grappling Hook is ready again after 3 turns with 2 players, 2 with 3 and 1 with 4.
- The Snowball of the Snowman is ready again after 5 turns with 2 players, 4 with 3 and 3 with 4, instead of always 3.
- The potion of renewal only ends a cooldown. It no longer gives back a use.
- Screens change through a short fade, and windows grow and disappear instead of jumping in. The profile slides in from the bottom.
- When an opponent is found, the ring of runes lights up with a sound before the match opens.
- In a room of friends and in a search for four players you see and hear who arrives.
- A new level is shown with its number and reward before the Crowns and Runes fly to the balance.
- A pawn added to the loadout jumps into its place.
- When your turn starts, the die moves once and a quiet sound plays.
- The icon of a pawn on the banner hops and shines when the pawn reaches home, and a card shines once when its ability is ready again.
- A match ends on the board: the camera moves to the home of the winner. After a win your pawns hop in confetti, after a loss the board gets dark. After the last round you see "No rounds left" first. A touch skips it.
- Confetti flies over home when a player gets a place before the end of a match.
- Traps and fire grow into place and shrink away, and a pawn gets smaller when it reaches home.
- A poisoned pawn glows green as long as the poison lasts.
- The result of a match opens step by step, with a different sound for a win and for a loss.
- A match has its own calm music.

## 0.9.1 (2026-12-25)

The app and the server have to be updated together.

- The die in the icon of the game is smaller, so the circle of runes is seen better.
- The music can be 15% louder: every position of its slider plays louder than before.
- You have 15 seconds for every action instead of 10.
- The game no longer makes the only possible move for you. The new switch "Automatic move" in the settings turns this on again.
- The number of the round appears and disappears together with the message under it.
- The Berserker can start its Rage only before the roll, so no turn of it is lost.
- The extra roll for leaving the start base is no longer shown as an effect of the pawn, because any of your pawns can use it. An extra roll above a pawn is only for that pawn.
- You can move the board a little up with a finger, into the place of the messages. The button for the whole board puts it back.
- The board and the menu button no longer flash before the screen with the players at the start of a match.

## 0.9.0 (2026-12-25)

The app and the server have to be updated together.

- A new set of pawns, the Pirate Crew. The Trapper moves there from the Barbarian Clan, and two new pawns join it:
  - **Cannoneer:** Cannonball takes the turn and hits the first pawn up to 6 tiles ahead, if it is an enemy. The enemy goes back 2 tiles and is stunned for 1 turn, and the recoil moves the Cannoneer back 1 tile. Ready again after 3 turns.
  - **Boatswain:** Grappling Hook pulls the nearest enemy up to 5 tiles ahead or behind to the other side of the Boatswain. When that tile is taken, the Boatswain captures the enemy. 2 uses, and it does not take the turn.
- The Runemage no longer leaves runes on the board. It gives a shield for 2 turns to any of your pawns on the track, also to itself, and is ready again after 7 turns.
- A pawn no longer needs an exact roll to enter home. Speed and the bonus of the Wolf always work there too.
- A stun also turns off passive abilities: the Siren pulls nobody and the Phoenix does not return.
- Abilities also work on the home lane. Only those that need a tile of the track do not: the Wizard, Trapper, Assassin, Cavalry, Cannoneer and Boatswain.
- Inferno has a new ability, Fire Trail. After each move it leaves fire on the tile where it stood. The fire burns for 3 turns and captures every enemy that stops on it. Pawns no longer burn near Inferno.
- A trap or fire placed on a taken tile replaces what lies there.
- The extra roll is now an effect with its own icon above the pawn. A pawn that leaves the start base has it until the roll.
- The Soul Collector's full collection turns into an extra roll without an end, shown with ∞. It lasts until the Soul Collector is captured.
- Nothing is shown above a pawn in home anymore, also not what its ability has collected.
- When a pawn gets an effect that it already has, the one that lasts longer stays.
- Higher rewards. In 1v1 a win gives 200 Crowns and a loss 80. With four players the places give 600, 400, 280 and 180. A win against bots gives 50.
- After a match the Crowns and Runes you earned fly to your balances in the menu.
- The game has a new icon: the die with a six in a circle of glowing runes. On Windows the file of the game has it too.
- The players before a match, in a search and in the result of a match of four stand at the same distances as everything else.
- A match of four gives more points for the level, and they depend on the place: 250, 190, 150 or 120. Before, it was 100 for a win and 60 for any other place, as in 1v1.
- A touch of your name in the menu opens your profile: level, collection, statistics of every mode, favorite pawns and commander, and the last matches with the points they gave.
- The name can be changed in the profile, once a day.
- A search cancelled right after it began could go on in the server. Now it always ends.
- Effects without an end stand at the bottom above a pawn, right over what its ability has collected.

## 0.8.1 (2026-12-25)

The app and the server have to be updated together.

- After buying a character in the loadout the same screen appears as in the shop, with the new card in turning rays of light. Then its window comes back, where you can put it into the loadout.
- A finger moves the screen in one direction only, chosen at the start of the movement. The list no longer goes up or down while you swipe between the tabs.
- A pawn that can leave the start base has a light blue frame and ring, and so has the tile it goes to. Green now means only a move on the board.
- What an ability has collected, e.g. souls, stands above the pawn with its effects, with its own icon at the bottom and the limit after the number, e.g. 1/3. Without a limit there is only the number.
- The number of the round stands in the gold line over the messages, so the board is higher and larger on short phones. It is gold when moves count twice, orange in the last 10 rounds and red in the last 3.
- A shield from a potion or a rune, and the stun after a charge, show the right number of turns at once. Before, a shield for 1 turn said 2 until the turn ended.
- In the choice of the game mode the mark of the chosen mode, the icon and the text are on one level.
- The button in the window after a disconnection is in the middle, and the messages about a lost connection are shorter and clearer.
- Whoever goes away, e.g. locks the phone, has 2 minutes to return after a bot takes over, and the window shows the time left. Then the match is lost, and the game goes back to the menu, which shows the penalty. A match against bots ends without a penalty.
- While a bot plays for an opponent, "Bot" and the time they have to return stand in place of the name, and a robot when they can no longer return.
- When everyone else has left, a window lets you take the win at once or play on against the bots.
- When the connection cannot be restored, e.g. because the game needs an update, a window says why and leads to the menu.

## 0.8.0 (2026-12-25)

The app and the server have to be updated together.

- Logging out starts the menu music from the beginning, and the old music no longer plays under it.
- After buying a character in the loadout its window stays in the middle of the screen.
- The rays of light behind what you have just bought and behind the pawns of a won match turn slowly.
- The second roll of the Oracle never gives the same result as the first.
- The screen before a match is new. In 1v1 the players slide in from both sides and the VS sign appears, with more players they slide in one after another. Then everyone but the player who starts gets dark, and the screen opens between the players like a gate.
- The whole game is 30% quieter at the same position of the volume sliders.
- You have 10 seconds for a turn instead of 20, and every action, such as a roll, a move or an ability, starts the time again.
- The match screen is new. Your commander stands in a circle over four larger pawn cards, the same as in the loadout. A green frame marks a pawn that can move, and a gold one an ability that can be used.
- Your die stands next to your name. Touch it to roll. It is thrown in place and shows its value until you move a pawn, and then the button that ends the turn takes its place. The dice of the others roll in their bases.
- The value of the die says what is added to it, e.g. 4 + 2 with speed.
- Every opponent is shown with their commander. The banner of a player shows the time during their turn, otherwise the effects that wait for them, and without any their pawns in home. Your own effects are always next to your name. Touch the effects to read what they do.
- All messages of a match stand in one place over the board: gold says what you can do, white what has happened, and red that something is wrong.
- Without a connection a bar appears on every tab of the menu and a message in a match. After 3 seconds in a match a window says that you were disconnected, and it closes by itself when you are back.
- When a bot takes over for you, a window says that you were disconnected and lets you return. Whoever does not return before the end of the match gets no reward, also when the bot wins.

## 0.7.0 (2026-12-24)

The app and the server have to be updated together.

- A match, also against bots, starts only with four pawns and a commander. Without them the Play button looks switched off, says what is missing and opens the loadout.
- The commander can be removed from a loadout, like a pawn. A touch of the empty place shows the list of commanders.
- An empty place in the loadout is exactly as large as a card.
- The settings start a little lower under the title.
- The time left of an effect stands above the pawn, with the icon of the effect on its left. More effects stand one above the other, the shortest at the bottom, in columns of three, up to nine.
- The icons of all effects are equally big, with new ones for stun, poison and speed.
- The shield rune is only its sign in a magic circle, both in the color of its owner.
- A plate above the board counts the rounds. It turns gold when the die starts to count twice, and orange and red before the last round.
- A match that reaches its last round shows on the result screen how far everyone was from home.
- When you can only move one pawn, the game makes the move for you.
- Matches are shorter. After 30 turns of each player the die counts twice, and a pawn no longer needs an exact roll to enter home.
- A match ends after 60 turns of each player in 1v1 and after 75 with 3 or 4 players. More pawns in home win, then fewer tiles left to home.

## 0.6.0 (2026-12-24)

The app and the server have to be updated together.

- You can keep three loadouts and switch between them with the tabs at the top of the loadout. The open one plays in a match. At first all three are your present loadout.
- The loadout has a new look over the whole width, with larger cards, a larger picture of the commander and without the title at the top.
- The pawns of the open loadout come first in the collection. The caption marks them, without a gold frame.
- Three new pawns, for 1000 Crowns or 100 Runes each. The Shaman gives speed to your next pawn when an opponent captures another one. The Chronomancer moves an enemy back 3 tiles. The Runemage leaves runes that shield your pawns.
- The Barbarian Clan and the Circle of Mages are complete sets of four pawns.
- Long names stay in the middle of the character cards.
- The cards of characters in the loadout and the shop no longer make a sound.
- Buttons sound only when you click them, not when a finger on them starts to scroll, and the click is a little quieter.
- A finger scrolls either sideways or up and down, never both at once.

## 0.5.1 (2026-12-24)

The server of 0.5.0 works with this version.

**Loadout and shop**

- The loadout marks its pawns and commander with a gold frame and a caption, and shows the prices of missing commanders. Its cards react to a touch.
- Missing pawns and commanders can be bought right in the loadout. The window of a character is now the same in the shop and in the loadout, with the exact rules under the line with an arrow and your balance above it.
- A price you cannot pay answers a touch and shows what is missing.
- The loadout can be pulled a little past its end, like the shop.
- The shop darkens the characters you already have.

**All screens**

- All windows with a title look the same, in the menu and in a match. The window with your place in a match has no cross, because you have to choose.
- Digits have one height in all texts, and the texts about turns have the right form.
- The shop, the loadout and the settings have the same bar with the title at the top.
- The settings use the whole width, like the other screens.
- All buttons have the same click, and similar texts have the same size on every screen.
- Colors and gaps are the same on every screen, also in the panel of a match. The card of a chosen pawn is as wide as the other panels.

**Match**

- The game no longer stutters while the starting player is drawn.
- In 1v1 the player banners no longer flicker before the match. The player who starts is lit at once.

## 0.5.0 (2026-12-24)

The app and the server have to be updated together.

**Characters**

- Berserker: rages for 3 turns and gets an extra roll for each of its moves, but is captured if the rage ends on the track.
- Snowman: stuns any enemy pawn on the track with a snowball.
- Phoenix: may return to your start tile right after a capture. Every enemy it captures raises the chance.
- Alchemist: brews a random potion of speed, shield or renewal for the next pawn you move.
- New commander Herald: always rolls a 6 while you have no pawns on the board.
- Oracle can be used again after 3 turns instead of once per match.

**Sets and rewards**

- Pawns belong to themed sets of four: Mythical Creatures, Barbarian Clan, Circle of Mages, Royal Court and Heralds of Doom. The loadout has a new filter by set. Some places in the sets wait for new pawns.
- Every pawn and commander has a drawn card in the color of its set. The loadout shows these cards instead of figures, and an empty place shows where a card belongs.
- Finished matches earn Crowns and level points, and every new level gives Crowns and Runes. Your balance is on the Battle tab.

**Shop**

- New Shop tab with all pawns and commanders. Pay with Crowns or Runes, whichever you choose.
- New players start with Wolf, Wizard, Snowman, Poisoner and Oracle, and unlock the others in the shop. Existing accounts keep every pawn they have.
- Every day two pawns are cheaper and a free gift is waiting.
- The missing pawns of a set are cheaper together, and a complete set gives Runes.

**Match**

- Matches run more smoothly on phones, and the game no longer stops for a moment when an effect is shown for the first time.
- The colors of the board and the pawns are more vivid.
- After 3 turns without a pawn on the board, the next roll is a guaranteed 6. The die shines, and the roll button counts the turns.
- Stunned, shielded and raging pawns have an effect around them, with one color for each: gold, light blue and red.

## 0.4.0 (2026-12-24)

The app and the server have to be updated together.

**Match**

- Matches of up to four players: 1v1v1v1, or you against 1 to 3 bots. The match ends when only one player still has pawns on the way.
- New board with four bases for these matches. You are always blue, and the others are red, green and yellow in turn order.
- When the opponent leaves a 1v1 match, you win at once.
- Players who leave a match, or stay away until its end, have to wait before the next search: 2 minutes, then 10, 30 and 120 for the next leaves within 24 hours.

**Board**

- The track is shorter: 48 tiles instead of 56, and the home lane has 4 tiles instead of 5. Matches take less time.
- New look of the board in every match. Each color has its own element, sign and surroundings: blue is water, red is fire, green is nature and yellow is earth.
- Start bases are brighter, with borders in the color of their sign, and every home lane has one color.

**Interface**

- New main screen, with a list of game modes: 1v1, 1v1v1v1 and matches against one to three bots. The game remembers your last choice.
- New login, loading and search screens. A ring of runes lights up while the game looks for an opponent.
- Settings are split into sound, language and account, and the language is chosen in its own window.
- New "Opponent found!" screen before a match, and a larger opponent's bar during it.
- In 1v1v1v1 all four players are shown before the match, and the result lists their places. A player with all pawns home can keep watching or leave without a penalty.
- During a match the panels of opponents who wait for their turn are darker.
- The seconds left in a turn stand level with the time bar.
- A menu during a match, with the volume and a way to leave. The Android back button opens it too.
- After leaving a match early, the main screen counts down to the next one.
- New victory and defeat screens, with the winner's pawns on the podium and the number of pawns both players brought home.

**Pawns**

- Pawns stand on a simpler base: a smooth stone with a plain gold ring, without signs.

## 0.3.0 (2026-12-23)

The app and the server have to be updated together.

**Balance**

- **Siren** pulls at the start of her owner's turn instead of the enemy's. After she moves, the opponent has a whole turn to get away.
- **Trapper:** traps are visible to both players all the time, in the colour of their owner. A tile has room for one trap.
- **Cavalry** stops at the nearest pawn. It captures an enemy, or stops right before your own pawn or a Jester. It is stunned only when it reaches a corner, and no longer jumps over pawns.
- **Start tiles** protect nobody. Pawns that stand there can be captured by moves and by every ability, and an opponent may stop on your start tile until you roll a 6 and capture them.
- The bot plays by the new rules and goes around enemy traps.

**Interface**

- Shorter pawn descriptions with highlighted keywords. The exact rules unfold under "Details".
- The loadout shows the four pawns first and the commander in a slim strip below them.
- Calmer buttons with a lower edge, and smoother colours on all blocks.

**Board**

- The start bases stand on grass, with stones in the corners instead of lamps.
- The start tile has a round rune with a star.
- Runes in the bases and on the start tiles have the colour of their owner.
- Traps look like simple bear traps, with a plate in the colour of their owner.

## 0.2.0 (2026-12-23)

**Pawns**

- Five new pawns: Inferno, Soul Collector, Cavalry, Famine and Siren, each with its own model, icon, effects and sounds.
- A captured pawn gets all its ability uses back.

**Screens**

- New look of the main screen, the loadout and the match.
- The loadout shows pawns in a case, with cards and filters.
- The match has zoom and cards with the abilities of the pawns.
- Screens fit phones of every size.
- English is the default language.

**Match**

- Touching the screen anywhere takes the match back from the bot.
- The bot plays better and knows the abilities of all pawns.

**Server**

- Limits on the size of requests and other security fixes.

## 0.1.1 (2026-12-23)

- A new server address works without restarting the app.
- In test builds the server address can be changed from the loading and login screens.
- The connection test also tries to log in to the game.

## 0.1.0 (2026-12-23)

First playable version.

- Guest account, main screen, loadout, search for an opponent and settings, in Polish and English.
- 1v1 matches on a track of 56 tiles, with 4 pawns for each player.
- Six pawns: Wolf, Jester, Wizard, Poisoner, Trapper and Assassin. One commander: Oracle.
- A bot takes over for a player who stops playing.
- Effects and sounds.
