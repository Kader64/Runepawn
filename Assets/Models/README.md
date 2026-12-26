# Models

3D models for Runepawn: pawns, board, die and commanders. This module has no code. It implements the names from `Shared/Contracts/Assets/AssetNames.cs` (`AssetFolders.Models`, `ModelNames`).

- Sources: `Assets/Models/*.blend` (Blender 5.3).
- Game exports: `Client/Assets/Models/*.glb`.

| File | Contents | Triangles |
| --- | --- | --- |
| `pawn_base` | Shared base of the Runestone set, with the `HeadSocket` node | 5.6k |
| `head_wolf`, `head_jester`, `head_wizard`, `head_poisoner`, `head_trapper`, `head_assassin`, `head_inferno`, `head_soul_collector`, `head_chivalry`, `head_famine`, `head_siren`, `head_berserker`, `head_snowman`, `head_phoenix`, `head_alchemist`, `head_shaman`, `head_chronomancer`, `head_runemage`, `head_cannoneer`, `head_boatswain` | Interchangeable heads. `head_runemage` is the Warden | 2.9k–8.9k, new ones up to 6k |
| `board` | Track, rim and the crystal in the middle, without the four sides | 3.5k |
| `side_blue`, `side_red`, `side_green`, `side_yellow` | Side of a player: start base with its surroundings, start tile and the four home tiles | 10.2k–11.4k |
| `side_grove` | Side where nobody plays, with a stone circle for the die | 6.7k |
| `dice` | Die | 4.7k |
| `trap` | Trapper's open bear trap | 1.3k |
| `fire` | Inferno's fire on a tile, a flame in a magic circle | 1.5k |
| `commander_oracle` | Oracle | 11.9k |
| `commander_herald` | Herald | 12.2k |

## Made for a phone

On a phone 1080 pixels wide a tile is about 88 pixels, so a head is about 60 pixels wide. Every new or changed model keeps to this:

- One big idea in the silhouette says who the pawn is or what it does, e.g. a hat, a shield or horns. A second one only competes with it.
- Every part is at least 0.06 units in its longest direction, which is 5 pixels, and lines are at least 0.03 thick. Only the light and the pupil of an eye may be smaller. Leave out stitches, scales, small bones, signs and thin sticks.
- A few large shapes instead of many small ones: five locks of hair, not eleven, and a smooth jaw instead of a row of teeth.
- Nothing floats around the head, because it hides the pawns and tiles behind it and looks like an effect.
- A head has at most 6000 triangles, better about 4000. `check_models.py` checks this. The older heads over the limit are listed there: when one of them is changed, simplify it and take it off the list.
- Look at the model from the game camera at its real size before you show it, not only from near.

## Units and orientation

One unit is one board tile. The front of a figure is +Z in Godot (-Y in Blender).

- **Pawn:** the origin is at the bottom centre. Attach a head as a child of `HeadSocket` with no offset, rotation or scale.
- **Pawn sets:** the foot, a smooth stone with a plain gold ring, is the same for every pawn in every set. A new set changes only the clothes above it (`foot` and `runestone_robe` in `Tools/pawn_base.py`).
- **Head:** the origin is the centre of the socket. The neck radius is 0.115 so it fits the collar. The head tilts back so the face is readable from the game camera.
- **Commander:** the origin is under the feet.
- **Trap and fire:** the origin is the centre on the tile surface. A pawn can stand in it.
- **Die:** the origin is the centre, the side is 1. At zero rotation: +Y = 1, +Z = 2, +X = 3, -X = 4, -Z = 5, -Y = 6.
- **Board and sides:** the origin is the centre of the board, the top of the tiles is y = 0, tile centres are at whole coordinates from -5 to 5. A side is made for the bottom of the screen (+Z). Turn it by quarter turns to put it elsewhere.

## Board

A match uses one `board` and four sides. Every colour has an element: blue is water, red is fire, green is nature and yellow is earth.

| Node | Model | Position |
| --- | --- | --- |
| `Track_00`–`Track_39` | `board` | Track tiles, clockwise. The start tiles 0, 10, 20 and 30 belong to the sides |
| `StartBase_0`–`3` | sides of players | Places in the start base |
| `Home_0`–`3` | sides of players | The four home tiles with a gold edge. 0 is the farthest one, next to the crystal, and is taken first. y = 0.05. The game shows finished pawns there at 0.7 of their size |
| `SignBase`, `SignStart` | sides of players | Signs in the start base and on the start tile. Turn them back by the turn of the side, so that they stay upright |

The die rolls on a flat place: in the middle of a start base (radius 0.4, centred at (-3.5, 0, 3.5) in Godot) or on the stone circle of a grove (radius 0.8, centred at (-2.9, 0, 2.9)).

**Colours of a side** are in `TONES` in `Tools/sides.py`: one for the tiles, a light one for the circle, and one dark tone for the sign and every ring. Keep to these, so that the board stays calm on a small screen. `screen()` turns a colour as seen in the match into a vertex colour, for the light set in `BoardStage`.

**Size of the board** follows from `REACH` in `Tools/board.py`. The numbers in `Board` in the contracts and in `BoardLayout` have to match it.

The import of the board and the sides has `generate_lods` off. Simplified meshes lose the round shape of the circles.

## Materials

There are no textures. Surface colors and soft shadows are stored in vertex colors.

| Material | Use |
| --- | --- |
| `Painted` | Stone, leather, fur, cloth |
| `Metal` | Gold and steel |
| `PlayerColor` | Set the albedo color to the player's color (pawn base, commander, Chivalry's plume, the plate of the trap, the whole sign of the fire) |
| `Rune` | Turquoise glow, the same for both players |

The signs are original. Do not replace them with historical runes, because some of those are used as hate symbols.

## Rebuilding and checking

```
blender --background --python Assets/Models/Tools/build_models.py -- [names, default all]
blender --background --python Assets/Models/Tools/check_models.py
blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> <set|game|dice|commander>
```

The build overwrites the `.blend` and `.glb` files, including manual edits made in Blender.

`check_models.py` checks names, materials, the fit of every head, the die size, the places for the die, the signs, and that the track and the home tiles have no gaps.
