# Interface style

How every screen looks and how its parts are spaced. Read it before you draw, build or change anything a player sees. Nothing is placed by eye: every position, size and gap comes from a rule below. A new need gets a new rule here first.

**Build from shared parts.** The rules and the list of ready parts are in [`Client/Ui/README.md`](../Client/Ui/README.md). Read it before you build anything new.

The files and theme names are in [`Assets/Ui/README.md`](../Assets/Ui/README.md). The colors and shapes are defined in `Assets/Ui/Tools/shapes.py` and the theme in `Assets/Ui/Tools/build_ui.py`. When this page and those files differ, the files show what the game has now and this page shows what to use next.

## Spacing

Sizes are in units of the 1080 wide viewport. In the code they are in [`Client/Ui/Spacing.cs`](../Client/Ui/Spacing.cs). Take them from there and do not write the numbers again in a component or a screen.

| Rule | Value |
| --- | --- |
| Distances | Multiples of 8. Use 8, 16, 24, 32, 40, 48, 56 or 72 |
| Edge of the screen | 24 on the left and right, so the content is 1032 wide |
| Grid | 12 columns of 64 with gaps of 24 |
| Two, three or four things in a row | 504, 328 or 240 wide, always with gaps of 24 |
| Small things of one kind in a row: filters, gems, the four cards of a match | Gaps of 8 |
| A thing and its own label or price | 16 |
| Parts of one section | 24 |
| Things in a row that do not belong together, e.g. two tags | 40 |
| Two sections | 72. In the shop 136, because every section has its own color |
| Window over the screen | 960 wide, content 48 from its edges |
| Title of a window and the line below it | 8, and 24 to the next part. The same in every window |
| Touch area | At least 110 high. A lower label, such as a price, is part of a larger area that reacts |

## Header

Every screen of the menu except Battle and the loadout starts with `ScreenHeader`: a bar 136 high with the title 96 on the left. A screen that lies over the tabs has the button to go back on the right, a `HeaderButton` of 216 x 112. Its letters and the letters of the title have the same middle. The content starts 72 below the bar, and at least 40 on a short screen, unless the screen scrolls. The title keeps 41 between its baseline and the gold line. Only the shop shows the balances in it. The list scrolls under the bar.

The loadout has no bar and no title, because the tab bar already says where the player is. It starts with the tabs of the loadouts, which scroll away with the list. The balances appear at the top only while something is for sale in an open window.

A section of the loadout has its name on the left and the line with gems after it. Ribbons are only for the sets.

## Blocks with numbers

The profile is a list of blocks over `background_runes.svg`, which has one color, so that the texts are easy to read.

- A block is a `BlockPanel`: `night`, corners 26, a gold frame of 8. The same without gold, `QuietBlockPanel`, is for what matters less, e.g. a match that was not won.
- A block with one number is 192 high: the number 84 in the accent color, 24 below it the label 40. A block with a line of text is 120 high.
- The space above the letters and below them is the same. It is measured to the capital letters and to the inside of the frame, not to the line of text. `Look.Letters` places a text this way.
- A button next to a picture, such as the one that changes the name, has the same middle as the picture.
- A number never gets smaller to fit. From a million it is shortened, e.g. 1.2M.
- Bars of parts (`ValueBar`) are 32 high in a list and 44 alone. The most important one is gold, the others are violet.

## Alignment

- Things in one row have the same height, and things in one column start at the same place.
- An icon and a number form two fixed columns. Do not center them together, because then every price starts somewhere else.
- In a price: the icon is 56 wide and starts 24 from the edge, the number starts 16 after the icon, and the old price ends 24 from the right edge.
- In a row of filters the text starts right after the icon, so every button of the row reads the same way.
- A figure stays inside the window of its card with everything it holds or wears.
- A character card is drawn on 240 x 322 units. The icon of the ability is 40 x 40 at (28, 28), the same distance from the top and the side of the window and clear of its cut corner. The letters of the name are centered on y = 274.
- Behind the figure of a card are a pale sun in two rings and mountains only at the sides, all in the colors of the set. The middle stays bright and far away. No particles.
- A dark card is one the player can do nothing with here: owned in the shop, not owned in the loadout. A character of the loadout has only the plate "Equipped" in the place of a price, and its pawns come first in the list. No check marks on cards.
- Every card gets a little smaller under the finger.
- Rays of light, behind what the player has just bought and behind the winner, start in the middle of what is in front of them and make a whole turn in 24 seconds.
- Crowns and Runes from a match appear on the front of the podium, below the pawns, as large amounts, e.g. +180, for about a second. Then up to 12 coins and crystals fly to the balances one after another. The balance grows and its icon jumps a little with each one that lands. All of it takes less than 3 seconds, blocks nothing, and ends at once when the player opens another tab.
- A button that is blocked, e.g. by a price that is too high, looks switched off but still answers: it moves a little to the sides, and the reason (the balance and the note) gets a red tint that fades. Nothing jumps or grows. When the reason is on another screen, it is written below the button and the touch opens that screen.
- A character card always has the icon that says what limits the ability, on every screen.
- A question, a choice or a message uses one window, `TitledWindow`: the title 84, the line, the content, the main button and below it the other one. Only the color of the title may differ. It has a cross only when the player may leave without choosing.
- The room of friends lies over `background_room.svg`, the landscape of the menu later in the evening: the sky is dark and calm behind the blocks, and the sun and the stones are in the free place around the button.
- A place in a room of friends is a block with the picture 112, the name and below it the state in its color: green for ready, gold for the owner, red without a connection. A free place has no gold. What the owner can do with a place is on its right.
- An offer during a search stands above the button to cancel, in a place that is empty until then, so nothing moves under the finger.
- Without a connection every screen shows the same `ConnectionBar`, 96 high and 8 above the panel at the bottom. It covers nothing the player must touch and blocks nothing. In a match the same is said by the `MessageBar`, and a `TitledWindow` "Disconnected" takes its place after 3 seconds. The same window stands there while the bot plays for the player.
- The window of a character is the same on every screen: the mountains of its set, its group on the lower edge of the picture (the set of a pawn, "Commander" for a commander), the name, the ability, and one row of buttons 144 high. A line with an arrow below the description unfolds the exact rules and folds them again. While something is for sale, there is a note above the buttons and both balances stand at the top of the screen.
- A price on a card is centered in its width, at the bottom of the portrait. It never covers the eyes.
- The number of the round in a match is written into the upper gold line of the messages, 44 high between two gems. It is only "Round 12", in the last 10 rounds "Round 52/60" and at the end "Last round". It is cream, `ember` in the last 10 rounds, and red with a slow pulse in the last 3. The line and the number appear and disappear together with the message.
- The menu button of a match is in the right corner next to one or two opponents, who stand on the left. With three it stands on the messages, in the middle between their two lines, and the texts leave the same space on both sides.
- The match from top to bottom: the opponents, the message with the round in its upper line, the board, the viewer's banner with the die, and the cards. The board stays bright all the time, and what can be used is marked instead.
- A player in a match is a commander in a circle with a rim in the color of the player, and a plate as high as the circle. The viewer's one is larger, violet with a blue rim, and stands 24 above the panel with the cards. The plate has two rows with the same space above, between and below them: the name, and the one thing that matters now. That is the time during the turn, otherwise the effects that wait, and without any the pawns in home.
- The banners of the opponents are 8 apart, and three of them fill the row.
- The name of a player in a match that does not fit ends with `…`, also when only a few letters are left.
- The plate with the uses of a commander is 80 high with symbols of 40, so there is at least 8 of the plate around them.
- Effects on a banner are icons with a dark edge and without a plate. An opponent has them in the second row, and the viewer next to the name all the time. An effect that works on one pawn has the head of this pawn before the icon. A number under the icon says how many turns it lasts, and `+2` that two more did not fit.
- A frame of light around a card, a commander or a pawn means that it can be used now: green `#4dff7c` for a move, light blue `#28cdf2` for leaving the start base, gold `#ffb52e` for an ability. Nothing else in a match is lit like this. Cards without a frame are dark.
- All messages of a match stand in the `MessageBar` over the board. Gold is a decision of the player and stays until it is made. Cream is something that has happened and disappears by itself. Coral is a problem and stays until it is over. The second line only adds a detail, and never lists what else can be done.
- The place on the right of the viewer's banner holds one thing: the die, the button that ends the turn, or the one that takes a choice back.
- An empty place is a plain flat recess, exactly in the shape and size of the card or picture that belongs there, without a picture or text in it.
- The loadout is a band from edge to edge between two gold lines, in the violet and with the runes of the background, only lighter. The commander has an oblong bar of dark glass under the cards: a picture as wide as a card in a gold frame, and the name next to it, without a description. Without a commander the same place says so, and a touch scrolls to the list of commanders. The four cards fill the content, 246 wide with gaps of 16. The tabs grow out of the band: the chosen one has its color and gold frame without a line between them, the others are darker and 14 lower.
- The ribbon of a set is 856 x 128, with its text 72 from both ends. Its color comes from the set.
- Nothing stands in front of a window in the wall. The shop has one row of three large windows, only at its very top, 72 above the first ribbon.
- A long list has no floor or other ending. It can be pulled a little past its end and springs back.
- Center an icon and its text on the face of a button, without the thick edge below it.
- Icons of one group fill the same box. The coin is 90 x 94 and the crystal 90 x 98 on a field of 100 x 100, with the outline and with the same middle.
- A symbol inside an icon is centered by its real edges, not by its drawing field.
- Check the result by measuring pixels on a screenshot, not by looking.

## Animations

- An animation of the interface shows where something came from or what has changed. It never makes the player wait for a touch: what is new can be used from its first moment. All of them use `Motion`.
- A screen takes the place of another through the dark in 0.3 s. A window grows from 92% in 0.15 s while the shade gets dark, and goes away the same way. The profile slides from the bottom in 0.25 s.
- A thing that becomes important gets larger once and returns, 0.3 s: the die when the viewer's turn starts. It does not repeat, and the banner does not move.
- A pawn that reaches home makes its icon on the banner hop and shine for 0.3 s. An ability that is ready again lights its card gold once for 0.4 s, and the frame does not stay.
- A pawn added to the loadout jumps into its place in 0.2 s. The cards that stay do not move.
- When a match is found, the whole ring of runes lights up for 0.5 s before the match opens.
- A room of friends takes the place of the Battle tab from a little below in 0.25 s, and the tab comes back the same way. Whoever arrives in a room or in a search for four jumps in with a sound. Those who were there already do not move. Getting ready in a room has no animation and no sound, because a player can do it again and again.
- A new level is a plate over the podium for 1.5 s with the number and the reward. The coins fly after it. The amounts of both are together in the balance.
- A match ends on the board: the camera goes to the home of the winner in 0.8 s. A win has hopping pawns and confetti for 2 s, a defeat gets dark for 1.5 s. A touch skips it. A place before the end of the match has a small confetti for 1 s.
- A trap or a fire grows and shrinks in 0.25 s. A pawn that reaches home only gets smaller in 0.4 s, with a sound.
- The result of a match is complete after 1 s: the background gets bright, the pawns jump onto the podium, and the rows and the button slide in.
- The music of a match is calmer and quieter than the one of the menu, and ends with the match.

## Shapes

Every button, card and panel is the same slab with cut corners, `slab()` in `shapes.py`.

| Part | Look |
| --- | --- |
| Outline | 6, dark, around everything |
| Corners | Cut at 45 degrees. 22 to 26 on small parts, 30 to 40 on cards and rows, 46 to 60 on large buttons and windows |
| Lower edge | 6 to 8 on small parts, 9 to 14 on large ones |
| Gold frame | 7 to 13, only for the main action, a chosen thing or a window |
| Light | A bright line on the upper edge, and a soft shine on buttons |

Round corners, thin lines and drop shadows are not used. The only circles are the portraits of the commanders in a match.

## Colors

| Name | Top, bottom, edge | Meaning |
| --- | --- | --- |
| `ember` | `#f0744a` `#cf4524` `#7d2413` | The most important action |
| `violet` | `#7a59b3` `#553a84` `#2c1d47` | Other actions, cards and windows |
| `night` | `#3d2a66` `#2a1b47` `#150c28` | Quiet panels |
| `cream` | `#fff6e3` `#ecd9b4` `#a08455` | A chosen filter, prices |
| `gold` | `#ffc766` `#f0a83f` `#9a5a12` | Names of pawns, chosen or ready |
| `off` | `#5b4d7a` `#483c66` `#2a2040` | Not available |
| `blue` `red` `green` `yellow` | see `shapes.py` | The four players |

| Single color | Value | Use |
| --- | --- | --- |
| Outline | `#1b1133` | Every outline, also around text |
| Cyan | `#5ff3ea` | Small gems, runes and the premium currency |
| Text | `#faeed6` | On dark parts. On cream and gold use `#2b1533` |
| Quiet text | `#d9cbee` | Notes |
| Accent text | `#ffc85c` | Names of abilities, small headings |
| Good, bad | `#8dffba`, `#ffab94` | Success, an error or something missing |

The names of these colors in the code are in [`Client/Ui/UiColors.cs`](../Client/Ui/UiColors.cs). `UiStyleTests` finds text sizes, colors and gaps written by hand in the screens and in `Client/Ui`, and allows none. A new color gets its name and meaning there first.

Most of the interface is violet. A new area that needs another color uses wood `#8a4d2b`, green stone `#2f6468` or sand `#c9a878`. The shop uses all three: the wall is stone, the frames of the windows are sand and their bars are wood.

## Text

One typeface, Grenze: ExtraBold for titles, names, buttons and numbers, SemiBold for sentences.

| Size | Name | Use | Dark outline |
| --- | --- | --- | --- |
| 160, 200 | `Place`, `Result` | The result of a match | 44 |
| 112 | `Title` | A title over the whole screen | 30 |
| 104 | `Play` | Play | 28 |
| 96 | `Screen`, `LargeButton` | The title in the bar of a screen, the large button of a window | 22 to 28 |
| 84 | `Window` | The title of a window | 22 |
| 76 | `Heading` | The heading of a section | 22 |
| 60 | `Strong` | Main button, the name of an ability | 18 |
| 52, 54 | `Button`, `Subheading` | Button, subheading | 14, 16 |
| 44 | `Text` | Normal text | none |
| 40 | `Note` | Notes, names on plates | none |
| 38 | `Small` | Filters, an old price | none |

- There are no other sizes. The names are in `TextSize` in `Client/Ui`. Inside a part that is drawn larger or smaller as a whole, such as a character card, the size is in the units of that part.
- Take the size from the theme. Do not make text smaller to fit one long word: choose a size that fits the longest one, in Polish and in English, and use it for the whole group.
- All digits have one height (`lnum`). In prices, balances and clocks they also have one width (`tnum`), so that they stand in columns. The theme sets both, because Grenze has old style figures by default.
- A text with a number has the right form of the word, e.g. "3 tury" and "5 tur". See `Plurals` in `Client/Ui`.

## Icons

- Drawn on a field of 100 x 100 with an outline of 7, two or three flat tones, light from the upper left.
- One idea per icon, readable at 48 units.
- Icons in the tab bar are violet, and gold when chosen.
- Crowns are a round gold coin with a crown. Runes are a cyan crystal with a flat front face and the rune Mannaz, with the same round ends as the runes in the backgrounds. The two differ in shape, not only in color.
- Runes come from `RUNES` in `shapes.py`. Do not use runes known today as signs of extremist groups, such as Othala, Algiz, Tiwaz and Sowilo.
- The icon of the game is the die from the match with six on top, in a full circle of glowing runes, over the sunset and mountains of the menu. No pawns and no text. Everything important is inside the circle that Android leaves of an icon.

## Pictures and 3D

- Pawns, commanders, the podium and larger objects are 3D models or pictures made from them, with soft rounded shapes and no outline. Flat drawings with an outline are for icons, frames, backgrounds and character cards. Lists of characters, as in the loadout and the shop, show cards and not models.
- The light is the one in `PawnPodium.cs`: a warm lamp `#fff1dc` from the upper left and violet light `#d8ccf0` around.
- Backgrounds are flat shapes: sunset sky, mountains and stones with glowing runes. A view through a window is the menu background, not a new picture.

## Older screens

These parts are from before the grid. Bring them to it when their screen is changed next, not in unrelated work.

- Frames in the theme have inner margins such as 14, 22 and 36.
