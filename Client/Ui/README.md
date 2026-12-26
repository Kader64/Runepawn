# Ui

The components that the screens share: cards, buttons, windows, plates and the list that springs back. A screen puts them together and says what they show. When two screens need the same thing, it belongs here, so that one change reaches all of them. A part that exists only on one screen and needs its rules, e.g. the timer of a turn, stays in its module and is built from these components.

## Rules for building an interface

Approved by Kader. They apply to every change that a player sees.

1. Before you build a part of the interface, read the two lists below and use what is there.
2. When something almost fits, give it an option instead of making a copy. Do not add an option for the logic of a single screen.
3. When nothing fits, look at the [parts that stayed in the modules](#parts-in-the-modules). If one of them fits, move it here and use it in both places. Do not search the code of other modules, the list is enough.
4. When still nothing fits, build a new part. Buttons, cards, windows, headers and animations of the interface go here from the start. A part of only one screen goes to its module.
5. Take distances from `Spacing`, colors from the theme and `UiColors`, fonts from the theme, and sizes of text from the theme or `TextSize`. Do not write them by hand: `UiStyleTests` finds it, here and in the modules.
6. Everything graphic that is used more than once is shared: fonts, colors, icons, pictures, frames, sounds of the interface and animations, not only components. Files are in [`Assets/Ui`](../../Assets/Ui/README.md), and the fonts and the theme in `Client/App/Theme`.
7. Only looks, animations and touch are here. No requests to the server, no purchases, no rules of the game and no knowledge about a module: a component gets its data and reports what the player did. It uses `Shared/Contracts` and nothing else of the game, and the architecture test checks it.
8. Whoever adds, changes or moves a part corrects the lists in the same pull request, one line for each part.
9. After a change here, check all screens that use the part. Show a change of the look to Kader before merging.

Texts used by several screens are in `Translations`, under keys that start with `ui.`. What the distances and colors mean is in [`Docs/ui-style.md`](../../Docs/ui-style.md).

## Shared parts

| Part | What it is |
| --- | --- |
| `WindowLayer` | The base of everything that covers the whole screen: the shade, and no swipes for the menu under it. It appears and disappears by itself. `IsOpen` says whether it can be used, `Visible` is also true while it disappears |
| `Motion` | One short animation of the interface, and the times and shapes that all of them use |
| `ScreenFade` | The dark cover while one screen takes the place of another |
| `SheetWindow` | A `WindowLayer` with a window over the whole screen with a shade and a cross. Keeps clear of the camera hole and system bars |
| `Middle` | Keeps its child in the middle without growing with it. `SheetWindow` uses it |
| `TitledWindow` | A `SheetWindow` with a title, a line and up to two buttons, for questions, choices and messages. The windows of the menu and of the match are such windows |
| `InputWindow` | A `TitledWindow` with a line to write in, which stays above the keyboard of the phone |
| `OfferWindow` | A `SheetWindow` that can take a payment: the balances above it, the buttons with prices and the note about what is missing |
| `CharacterWindow` | An `OfferWindow` about one pawn or commander. The same on every screen, only its end differs: an action, or a note and the prices |
| `NewItems` | What the player has just bought, over the whole screen with the turning rays. The same after a purchase in the shop and in the loadout |
| `WindowButtons` | The main and the second button at the bottom of a window |
| `FoldLine` | A line with an arrow that unfolds and folds the text above it |
| `CharacterCard` | Drawn card of a character. Dark when nothing can be done with it on this screen. In a match without a name |
| `RoundPortrait` | The commander of a player in a circle with a colored rim, dark or with a light around it |
| `CommanderPortrait` | Oblong picture of the commander of a loadout in a gold frame, or an empty recess of the same size |
| `ScreenHeader` | The bar at the top of a screen: the title, and the balances where something is for sale |
| `HeaderButton` | The button on the right of the `ScreenHeader`, e.g. to go back. It places itself in line with the title |
| `ScreenMessage` | What a screen shows until its content is loaded, and the button to try again after an error |
| `ConnectionBar` | No connection, the game is restoring it. Above the panel at the bottom of the menu |
| `MessageBar` | The one place for messages over a game: a decision, news or a problem, each in its color. The screen draws its upper line, which comes and goes with it |
| `ScreenBackground`, `WholeScreen` | A picture behind a whole page, also next to the camera |
| `SectionHeading` | The name of a section with the ornament line after it |
| `ValueBar` | A straight bar with a part of a whole: points of a level, or how often a place was taken |
| `VolumeSliders` | The volume of the music and of the effects |
| `SwitchRow` | A setting that is on or off: a name, a line of explanation and a switch that looks like the sliders |
| `ChoiceCard` | A wide button with an icon, a name, a line of explanation and a mark |
| `Avatar` | The first letter of a player's name, or a robot, in a frame |
| `PawnPodium` | Four pawns on the stone podium, in the color of a player or of the model. They can jump in one after another |
| `Rays` | Slowly turning rays of light behind something won or bought |
| `Models` | Loads 3D models and builds a pawn from its base and head |
| `DesignedPage` | A page that places its parts by a design for a tall and for a short screen |
| `ButtonSound` | The only click of the game, for all buttons of a screen, also of the ones added later. Every screen adds one. The cards of characters are silent |
| `UiSound` | One sound that plays to its end, also when its screen is gone |
| `CardButton`, `TouchButton` | A card that reacts to the finger, and a button with a touch area larger than its look |
| `ActionButton`, `Refusal` | A button that can be blocked. It then looks switched off, but a touch moves it a little and tints the reason. Use it instead of `Disabled` whenever the player could wonder why nothing happens |
| `Plates`, `BalancePlate` | Price, state, ribbon of a set, and how much of a currency the player has |
| `EarnedCurrency` | What the player has earned: the amounts, and coins and crystals that fly from them to the `BalancePlate`s |
| `SpringScroll`, `SpringPage` | A list that can be pulled a little beyond its ends and springs back, and the page in it. A finger moves it or something sideways, never both |
| `Swipe` | When a touch becomes a movement, and whether it goes sideways |
| `RuleText` | A description in the scheme from [`Shared/Balance`](../../Shared/Balance/README.md#descriptions) |
| `Spacing` | All margins and gaps. The only place where they are defined |
| `TextSize` | All sizes of text |
| `UiColors` | The colors that more than one part sets in code |
| `Plurals` | The form of a text that fits a number |
| `Look` | Small helpers for pictures and labels. `Letters` places a text by its capital letters, for equal space above and below |

## Parts in the modules

Each is used in one module, some of them on several screens of it. Move it here when another module needs it.

| Module | Part | What it is |
| --- | --- | --- |
| `Menu` | `TabPager`, `MenuTab` | Pages that change with a swipe, and a button of the tab bar |
| `Menu` | `WelcomePage`, `BattlePage`, `SearchPage`, `RoomPage` | `DesignedPage`s: loading and login, the Battle tab, the search, and the room of friends |
| `Menu` | `SearchOverlay` | Covers the menu during a search, shows its time and what the player can do instead |
| `Menu` | `RoomRow` | A place in a room: a player with a state, a bot or a free place, and a button |
| `Menu` | `FriendsWindow` | The `InputWindow` that opens a room or joins one with a code |
| `Menu` | `RuneRing`, `Runes` | The ring that shows the time of the search, and the shapes of the runes |
| `Menu` | `LevelBadge` | The new level and its reward, over the podium |
| `Menu` | `SearchBlock`, `SearchPlayers` | The time until the player may search again, and the players who wait |
| `Menu` | `LanguageWindow`, `ModeWindow` | Two `TitledWindow`s with a choice |
| `LoadoutView` | `CollectionCard`, `PawnCase` | A card with its state or price, and the case with the loadout and its tabs |
| `ShopView` | `ShopPage` | The `SpringPage` of the shop |
| `ShopView` | `Wall`, `SetWindow` | The wall of the shop, and the window of a set |
| `ProfileView` | `NameWindow` | The `InputWindow` with a new name |
| `MatchView` | `PlayerBanner`, `OpponentRow`, `CommanderButton` | A player during a match, all opponents, and the viewer's commander |
| `MatchView` | `PlayerPlate`, `ResultRow` | Players before and after a match |
| `MatchView` | `CardRow`, `PlayingCard`, `PawnCard` | The pawns of the player during a match, and what one of them can do |
| `MatchView` | `UseMarks`, `HomeRow`, `EffectIcon`, `EffectSheet` | Uses of an ability, pawns in home, an effect that waits, and the list of them |
| `MatchView` | `TurnSlot`, `SlotDie`, `TurnTimer`, `RoundLine` | The place for the die or a button, the die, the time of the turn, and the number of the round in a gold line |
| `MatchView` | `MenuWindow`, `LeaveWindow`, `DisconnectedWindow`, `FinishedWindow`, `MessageWindow` | `TitledWindow`s of the match |
| `MatchView` | `IntroOverlay`, `EndingOverlay`, `ResultOverlay` | The players before a match and who starts, which opens like a gate, the words over the board at the end, and the result. All are a `DesignedOverlay` |

The tests of `ShopView` and `LoadoutView` in `Client/Tests` cover them on real screens.
