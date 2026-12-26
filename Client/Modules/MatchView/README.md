# MatchView

The match screen: 3D board, players, die, legal moves, abilities, turn time, inactivity warning and result. It plays server events in order and computes no rules.

## Contracts used

| Contract | How MatchView uses it |
| --- | --- |
| `IMatchClient` | Finds the active match, joins it, sends actions and presence, leaves it |
| `ISettingsStore` | Volume in the menu of the match. Optional |
| `ILoadoutClient.GetCatalogAsync` | Names, descriptions and kinds of abilities on the pawn card. Optional |
| `IClientEventBus` | `MatchSnapshot`, `MatchUpdate`, `MatchEnded`, `InactivityWarning`, `SeatControlChanged`, `ConnectionStateChanged` |
| `IScreenNavigator` | Shows `Home` after the match, or when there is none |
| `ILocalizer` | Own texts under `matchview.`. Texts of the catalog come from LoadoutView |
| `Board` | Size of the track and the start tiles |
| `ModelNames`, `EffectNames`, `SoundNames`, `AudioBuses` | Assets. A missing one has a simple replacement |
| `UiNames`, `ThemeVariations` | Common look of the panels, buttons and symbols |

Whoever shows `ScreenId.Match` passes nothing: the screen asks for the active match by itself.

## Structure

| Folder | Content |
| --- | --- |
| `Logic/` | Runs without the engine. `MatchSession` orders messages and sends actions, `EventPlayer` turns events into animations, `TurnInput` turns taps into legal actions, `BoardLayout` knows where the tiles are |
| `Stage/` | 3D board, pawns, marks and effects |
| `Hud/` | Panels over the board |
| `MatchScreen` | Joins the three |

`Logic` sees the other two only as `IMatchStage` and `IMatchHud`.

## Behavior worth knowing

- **Order:** messages wait in a queue. When more than one waits, playback speeds up. The player can act only when the queue is empty.
- **State:** after the events of an update the board takes the positions from its `View`, so a mistake in an animation cannot last.
- **Gaps:** a missing event number makes the client join the match again. A snapshot stops all animations.
- **Screen before a match:** `GameStarted` is normally already included in the first snapshot, so the screen is also shown for a snapshot of turn 1 with all pawns in the start base.
- **Opponent found:** `IntroOverlay` covers the board from the first frame of the screen, also while the match is still loading. After a return to a match in progress `UncoverBoard` takes it away. In a new match it stays with all players until it is shown who starts. With more than two players a light jumps between them first. In a duel the starting player is lit at once, because the light would only flicker. This waits up to `IntroPreparationSeconds` for `EffectLibrary.WarmUp`, which holds up single frames.
- **Colors:** the viewer is always blue and at the bottom, whichever seat they have. The others are red, green and yellow in turn order. `SeatStyle` gives every seat its panel and color. Each color has its own side of the board (`Palette.Side`), and a grove fills the sides where nobody plays.
- **Opponents:** `OpponentRow` shows a `PlayerBanner` for each of them, wider ones for one or two, which stand on the left and leave the right corner to the menu button. The viewer has the same banner over the cards. It shows one `BannerState`: the time during the turn, otherwise the waiting effects, and without any the pawns in home. The viewer's effects are next to the name instead, also during the turn. The places are not shown before the end, because a player can still leave and lose theirs.
- **Die:** the viewer's one is `SlotDie` next to their banner. It waits turning slowly, is thrown in place and keeps its value until the move. The others' dice roll on the board: in a duel in the empty corner of the player, and with more players in the middle of the base. `DieMotion` calculates both throws backwards from the value of the server, so the die never has to be corrected at the end. `RollCaption` finds the steps added by speed in the legal moves, because the server does not send them.
- **Next to the banner:** `TurnSlot` has one thing at a time: the die, `End turn`, or `Cancel` while a target or a pawn for the commander is chosen.
- **Panels:** `MatchHud` joins them and knows what is open. `HudLayout` says where they stand, `TurnMessages` what the player has to do, and `ResultSummary` how the match has ended.
- **Messages:** `MatchHud.ShowMessage` chooses the most important one for the `MessageBar`: a problem, then what has just happened, then what to do next.
- **Effects:** a pawn shows the loop of every effect from `EffectNames.StatusLoops` and above it `EffectCounter`: a row with the icon and the turns for each, the one that ends first at the bottom. An effect without an end has ∞ in the place of the turns and stands below them, right above the stacks. More rows are smaller, and after every three effects there is another column. At most `EffectCounter.MaxShown` (9) are seen, and the next ones wait until a place is free. A pawn in home has no counter. What an ability has collected is the lowest row, with the icon `effect_stacks`, the number and `PawnState.MaxStacks` after it, e.g. 1/3. `PlayerEffect` is an effect that waits for the next turns of a player. The banner and `EffectSheet` also have room for ones that last several turns or work on one pawn, which the rules do not have yet.
- **Only move:** when the only legal action is a move and `ClientSettings.AutoMove` is on, the session sends it after `OnlyMoveSeconds`. An ability, a cure or a reroll that can still be used stops this, and so does an inactivity warning.
- **Rounds:** `RoundLine` shows `GameView.Round` in the upper line of the `MessageBar`, which it also draws. Both appear and disappear together. `RoundInfo` turns it into a stage with `LastRound` of the view, so a changed limit needs no code here. The last round is announced with its first turn. On the shortest screens the messages lie on the wall of the board, which keeps its size.
- **Guaranteed 6:** the message says how many turns are left. Such a roll plays `dice_lucky` together with the normal one.
- **Things on the board:** a trap and a fire grow into place and shrink away in 0.25 s, without holding up the match. A pawn jumps onto its tile in home and gets smaller in the air.
- **Early finish:** confetti flies over the home of every player who gets a place. When it is the viewer, the board stays free for 1 s. Then `FinishedWindow` opens once, when the player gets a place and at least two others still play. From then on leaving has no penalty, so the menu does not ask. The window has no cross and the back button does not close it, because the player has to choose.
- **End:** before the result the board shows the home of the winner. `MatchEnding` says whose it is and how it looks, `BoardStage.PlayEndingAsync` moves the camera there, and `EndingOverlay` writes over it. The viewer's win and a place take 2 s with hopping pawns and confetti, a defeat 1.5 s in the dark. After the last round "No rounds left" comes first for 1 s. A touch or the back button skips all of it. The sound of the result plays here, so `ResultOverlay` plays it only when nothing was shown before.
- **Result:** `ResultOverlay` covers the match when somebody has won. The places come only from `MatchEnded.Places`, because a player who left is last even when the bot brings the pawns home. A match without a winner and problems use the window `MessageWindow`.
  After `MatchEndReason.RoundLimit` every row also says how many tiles the pawns still had to go.
  Its parts come in one after another, and the last picture is there after a second. A touch on the button counts from its first moment.
- **Attention:** when the viewer's turn starts, `MatchHud` moves the banner and `TurnSlot` once and plays `turn_start`. `PlayerBanner` hops the icon of a pawn that came home, and `PlayingCard` shines once when the ability is ready again.
- **Music:** `MatchMusic` plays `Sounds/match_music.ogg` more quietly than the menu and fades out on `MatchHud.Ended`. `Sounds/build_sounds.py` generates it, and its `.import` file makes it loop.
- **Leaving:** the menu (`MenuWindow`) asks through `LeaveWindow` first, which mentions the penalty unless only bots or friends play (`MatchSnapshot.Mode`). All these windows are a `TitledWindow` from [`Client/Ui`](../../Ui/README.md). The match goes on behind them. The back button opens and closes the menu, and never leaves by itself. After `LeaveMatchAsync` the player returns to `Home` without a result.
- **Camera:** `CameraFraming` fits the board between the panels, `BoardZoom` enlarges the picture with two fingers or the mouse wheel. One finger moves it, also up into half of the place of the messages, where every tile stays visible under them. A button brings the usual picture back.
- **Taps:** a pawn or its card at the bottom do the same. A pawn whose only action is a move goes at once. Otherwise its description opens. An ability always needs the Use button, and then a target if it has one.

## Phone sizes

The screen fits areas from 1080x1720 to 1080x2640 and an unfolded phone (1720x1920). Buttons stay out of the camera hole and the gesture bar and are at least 144 high and wide, which is 48 dp on a 360 dp wide phone. Panels are at most 1032 wide and stay in the middle. `Buttons_are_safe_and_large_on_every_phone` checks this. To look at it, run the demo with `--cutout=110 --bar=90`.

## Adding a pawn

No code here changes for a new pawn, ability or commander. The screen takes:

- the model by its name, and the picture on its card,
- the effect scene and sound by the ability's name. The scene says in its metadata when its result is seen and on which pawn it is played, see `Assets/Effects/README.md`,
- names and descriptions from the catalog.

At the start of a match `EffectLibrary.WarmUp` draws every effect scene once, too small to be seen, so the first use does not stop the game while shaders are prepared. New scenes are found by themselves. Anything else that first appears during a match belongs in the list in `BoardStage.BuildFor`.

A new effect starts in the [effect dictionary](../../../Docs/effect-dictionary.md). A status (`StatusEffects`) needs the texts `matchview.card.<id>`, `matchview.effect.<id>` and `matchview.effect.<id>_text` and a color in `Palette.Effect`. A new `CaptureCause` needs the text `matchview.event.captured_<cause>`. A test checks the texts.

## Looking at it without a server

```
dotnet build Client/Runepawn.Client.csproj
godot --path Client res://Tests/MatchView/match_demo.tscn
```

It plays a recorded match, of 3 or 4 players with `--players=4`. Arguments for single moments and screenshots are described in `Client/Tests/MatchView/MatchDemo.cs`.

`Client/Tests/App/animation_demo.tscn` plays the animations of the menu up to the start of a match, for a film. How to record it is described in `AnimationDemo.cs`.

The recording comes from the real rules engine. Make it again after a change to the rules or the board:

```
dotnet run -c Release --project Tests/Client.MatchRecorder
```
