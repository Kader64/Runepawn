# Models

3D models for Runepawn: pawns, board, die and commanders. This module has no code. It implements the names from `Shared/Contracts/Assets/AssetNames.cs` (`AssetFolders.Models`, `ModelNames`).

- Sources: `Assets/Models/*.blend` (Blender 5.3).
- Game exports: `Client/Assets/Models/*.glb`.

| File | Contents | Triangles |
| --- | --- | --- |
| `pawn_base` | Shared base of the Runestone set, with the `HeadSocket` node | 5.6k |
| `head_wolf`, `head_jester`, `head_wizard`, `head_poisoner`, `head_trapper`, `head_assassin`, `head_inferno`, `head_soul_collector`, `head_chivalry`, `head_famine`, `head_siren`, `head_berserker`, `head_snowman`, `head_phoenix`, `head_alchemist`, `head_shaman`, `head_chronomancer`, `head_runemage` | Interchangeable heads | 2.9k–8.9k |
| `board` | Track, rim and the crystal in the middle, without the four sides | 4.2k |
| `side_blue`, `side_red`, `side_green`, `side_yellow` | Side of a player: start base with its surroundings, start tile, home lane and podium | 9.9k–11.1k |
| `side_grove` | Side where nobody plays, with a stone circle for the die | 6.7k |
| `dice` | Die | 4.7k |
| `trap` | Trapper's open bear trap | 1.3k |
| `rune` | Runemage's rune, a shield in a magic circle | 1.5k |
| `fire` | Inferno's fire on a tile, a flat sign of a flame in a ring of the owner's color | 1.5k |
| `commander_oracle` | Oracle | 11.9k |
| `commander_herald` | Herald | 12.2k |

## Units and orientation

One unit is one board tile. The front of a figure is +Z in Godot (-Y in Blender).

- **Pawn:** the origin is at the bottom centre. Attach a head as a child of `HeadSocket` with no offset, rotation or scale.
- **Pawn sets:** the foot, a smooth stone with a plain gold ring, is the same for every pawn in every set. A new set changes only the clothes above it (`foot` and `runestone_robe` in `Tools/pawn_base.py`).
- **Head:** the origin is the centre of the socket. The neck radius is 0.115 so it fits the collar. The head tilts back so the face is readable from the game camera.
- **Commander:** the origin is under the feet.
- **Trap, rune and fire:** the origin is the centre on the tile surface. A pawn can stand in it.
- **Die:** the origin is the centre, the side is 1. At zero rotation: +Y = 1, +Z = 2, +X = 3, -X = 4, -Z = 5, -Y = 6.
- **Board and sides:** the origin is the centre of the board, the top of the tiles is y = 0, tile centres are at whole coordinates from -6 to 6. A side is made for the bottom of the screen (+Z). Turn it by quarter turns to put it elsewhere.

## Board

A match uses one `board` and four sides. Every colour has an element: blue is water, red is fire, green is nature and yellow is earth.

| Node | Model | Position |
| --- | --- | --- |
| `Track_00`–`Track_47` | `board` | Track tiles, clockwise. The start tiles 0, 12, 24 and 36 belong to the sides |
| `HomeLane_0`–`3` | sides of players | Home lane, in the direction of movement |
| `StartBase_0`–`3` | sides of players | Places in the start base |
| `Home_0`–`3` | sides of players | Places on the podium at the end of the home lane, y = 0.1. The node scale is 0.5: finished pawns stand there at half size |
| `SignBase`, `SignStart` | sides of players | Signs in the start base and on the start tile. Turn them back by the turn of the side, so that they stay upright |

The die rolls on a flat place: in the middle of a start base (radius 0.55, centred at (-4, 0, 4) in Godot) or on the stone circle of a grove (radius 1.15, centred at (-3.25, 0, 3.25)).

**Colours of a side** are in `TONES` in `Tools/sides.py`: one for the tiles, a light one for the circle, and one dark tone for the sign and every ring. Keep to these, so that the board stays calm on a small screen. `screen()` turns a colour as seen in the match into a vertex colour, for the light set in `BoardStage`.

**Size of the board** follows from `REACH` in `Tools/board.py`. The numbers in `Board` in the contracts and in `BoardLayout` have to match it.

The import of the board and the sides has `generate_lods` off. Simplified meshes lose the round shape of the circles.

## Materials

There are no textures. Surface colors and soft shadows are stored in vertex colors.

| Material | Use |
| --- | --- |
| `Painted` | Stone, leather, fur, cloth |
| `Metal` | Gold and steel |
| `PlayerColor` | Set the albedo color to the player's color (pawn base, commander, Chivalry's plume, the plate of the trap, the whole rune) |
| `Rune` | Turquoise glow, the same for both players |

The signs are original. Do not replace them with historical runes, because some of those are used as hate symbols.

## Rebuilding and checking

```
blender --background --python Assets/Models/Tools/build_models.py -- [names, default all]
blender --background --python Assets/Models/Tools/check_models.py
blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> <set|game|dice|commander>
```

The build overwrites the `.blend` and `.glb` files, including manual edits made in Blender.

`check_models.py` checks names, materials, the fit of every head, the die size, the places for the die, the signs, and that the track and the home lanes have no gaps.
