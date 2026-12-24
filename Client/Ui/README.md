# Ui

The components that the screens share: cards, buttons, windows, plates and the list that springs back. A screen puts them together and says what they show. When two screens need the same thing, it belongs here, so that one change reaches all of them. A part that exists only on one screen and needs its rules, e.g. the timer of a turn, stays in its module and is built from these components.

## Rules

- Only looks, animations and touch. No requests to the server and no knowledge about a module: a component gets its data and reports what the player did.
- It uses `Shared/Contracts` and nothing else of the game. The architecture test checks it.
- Texts used by several screens are in `Translations`, under keys that start with `ui.`.
- Distances come from `Spacing`, which follows [`Docs/ui-style.md`](../../Docs/ui-style.md) like the colors, graphics and the theme from [`Assets/Ui`](../../Assets/Ui/README.md).

## Components

| File | What it is |
| --- | --- |
| `SheetWindow` | Window over the whole screen with a shade and a cross. Keeps clear of the camera hole and system bars |
| `TitledWindow` | A `SheetWindow` with a title, a line and up to two buttons, for questions, choices and messages. The windows of the menu and of the match are such windows |
| `OfferWindow` | A `SheetWindow` that can take a payment: the balances above it, the buttons with prices and the note about what is missing |
| `CharacterWindow` | An `OfferWindow` about one pawn or commander. The same on every screen, only its end differs: an action, or a note and the prices |
| `FoldLine` | A line with an arrow that unfolds and folds the text above it |
| `CharacterCard` | Drawn card of a character. Dark when nothing can be done with it on this screen, with a gold frame when chosen |
| `ScreenHeader` | The bar at the top of a screen: the title, and the balances where something is for sale |
| `ChoiceCard` | A wide button with an icon, a name, a line of explanation and a mark |
| `Avatar` | The first letter of a player's name, or a robot, in a frame |
| `DesignedPage` | A page that places its parts by a design for a tall and for a short screen |
| `ButtonSound` | The press sound of all buttons of a screen, also of the ones added later |
| `CardButton`, `TouchButton` | A card that reacts to the finger, and a button with a touch area larger than its look |
| `ActionButton`, `Refusal` | A button that can be blocked. It then looks switched off, but a touch moves it a little and tints the reason. Use it instead of `Disabled` whenever the player could wonder why nothing happens |
| `Plates`, `BalancePlate` | Price, state, ribbon of a set, and how much of a currency the player has |
| `SpringScroll`, `SpringPage` | A list that can be pulled a little beyond its ends and springs back, and the page in it |
| `RuleText` | A description in the scheme from [`Shared/Balance`](../../Shared/Balance/README.md#descriptions) |
| `Spacing` | All margins and gaps. The only place where they are defined |
| `Plurals` | The form of a text that fits a number |
| `Look` | Small helpers for pictures and labels |

The tests of `ShopView` and `LoadoutView` in `Client/Tests` cover them on real screens.
