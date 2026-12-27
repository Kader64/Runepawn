# Interface graphics

The common look of all screens: backgrounds, frames, symbols and the project theme. The files contain no code, so every client module may use them by the names in `Shared/Contracts/Assets/AssetNames.cs` without a reference to another module.

| Names | What they are | How to use them |
| --- | --- | --- |
| `ThemeVariations` | Looks of buttons, panels and labels | `ThemeTypeVariation = ThemeVariations.PrimaryButton`, or `theme_type_variation` in a scene |
| `UiNames` | Pictures which a screen places itself | `GD.Load<Texture2D>(AssetFolders.Ui + UiNames.Logo)` |

The other files in `Client/Assets/Ui/` are frames which the theme cuts into nine parts. Do not use them directly.

To see everything at once, open `Client/Tests/App/ui_gallery.tscn` in Godot and press F6. The [approved designs](https://claude.ai/artifact/1NNyHoSLpWuvhvRqtRNE3e) show how they are meant to be combined.

## Style

The rules for spacing, alignment, colors, text and icons are in [`Docs/ui-style.md`](../../Docs/ui-style.md). In short:

- Every frame is a slab with cut corners: a dark outline, an optional gold rim, a thick bottom edge and a light top.
- Orange is for the most important action of a screen, violet for the other ones, gold for what is chosen or ready, grey for what is not available.
- Cyan is only for small gems and runes.
- Text on buttons and titles has a dark outline from the theme. Do not add another one.
- Backgrounds are drawn for 1080x2400. Use `StretchMode = KeepAspectCovered`, so that shorter and wider screens cut the edges.
- Sizes are in units of the 1080 wide viewport. Give buttons at least 110 units of height.
- `SetRibbonPanel` and `icon_set.svg` are white: tint them with the color of the set. Put `SetRibbonTrimPanel` over the ribbon without a tint.
- The gems on the sides of `PrimaryLargeButton` keep their shape only at the height they are drawn for, 250.

## Showing pawns

Cards use the drawn characters from `Client/Assets/Cards`. Everything else renders the real models, so that a new pawn needs no graphics here.

| Picture | Camera |
| --- | --- |
| One pawn | Field of view 18°, looking at the height 0.95 from an angle of 0.18 rad, 2.3 units of height visible |
| Pawns on `podium.png` (1080x900) | Field of view 15.6°, at (0, 5.9, 16.6), looking at (0, 0.45, 0). Pawns at scale 1.12 at (∓0.72, 0.75) and (∓1.45, -0.55), turned by ±0.18 and ±0.25 rad towards the middle |

Keep the ratio of the podium picture and fit it to the width. A camera which only keeps its vertical field of view cuts the outer pawns on tall phones.

## Character cards

The layers in `Client/Assets/Cards/` are put on each other in every module that shows a card. `CardNames` in the contracts has their names, sizes and places. Every figure is already placed in the window of the card, so a new character needs one transparent picture of 624 x 678 and no numbers in the code: the figure stays at least 8 card units from the frame, and only its body touches the bottom. `build_cards.py` draws that picture from the 3D model: add a line to `VIEWS` and run it with the name of the character. A new set needs a line in `CARDS` in `build_ui.py` and one in `CARD_COLORS` in `backgrounds.py`, which draw the frame and the mountains behind the figure.

## Changing the graphics

The SVG files and the theme are generated, so do not edit them by hand.

```
python3 Assets/Ui/Tools/build_ui.py
godot --headless --path Client --import
```

| File in `Tools/` | Contents |
| --- | --- |
| `shapes.py` | Colors, the slab and the runes |
| `icons.py`, `backgrounds.py`, `shop.py` | Symbols, ornaments, backgrounds, and the wall and windows of the shop |
| `build_ui.py` | All frames, the logo and `Client/App/Theme/runepawn_theme.tres`. Needs `fonttools` |
| `build_pictures.py` | The podium, rendered in 3D. Needs Pillow, Node and `npm install` in `pictures/` |
| `build_icon.py` | The icon of the game in `Client/Icon`: two layers and a one-color picture for Android, and `icon.png` for Windows and the window. Needs `pip install bpy`, Pillow and `npm install` in `pictures/` |
| `build_cards.py` | The figures on the character cards, drawn from the 3D models. Needs the same as `build_pictures.py`, and NumPy and SciPy |

A new file or variation also needs its name in the contracts. `Tests/Client.Tests/App/UiFilesTests.cs` compares them. Commit the `.import` files.
