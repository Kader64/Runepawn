# Models

3D models for Runepawn: pawns, board, die and commander. This module has no code. It implements the names from `Shared/Contracts/Assets/AssetNames.cs` (`AssetFolders.Models`, `ModelNames`).

- Sources: `Assets/Models/*.blend` (Blender 5.3).
- Game exports: `Client/Assets/Models/*.glb`.

| File | Contents | Triangles |
| --- | --- | --- |
| `pawn_base` | Shared base of the Runestone set, with the `HeadSocket` node | 5.6k |
| `head_wolf`, `head_jester`, `head_wizard`, `head_poisoner`, `head_trapper`, `head_assassin`, `head_inferno`, `head_soul_collector`, `head_chivalry`, `head_famine`, `head_siren` | Interchangeable heads | 2.9k–8.9k |
| `board` | Cross board with position nodes | 37k |
| `board_four` | The same board with four start bases, for 3 and 4 players | 37k |
| `dice` | Die | 4.7k |
| `trap` | Trapper's open bear trap | 1.3k |
| `commander_oracle` | Oracle | 11.9k |

## Units and orientation

One unit is one board tile. The front of a figure is +Z in Godot (-Y in Blender).

- **Pawn:** the origin is at the bottom centre. Attach a head as a child of `HeadSocket` with no offset, rotation or scale.
- **Pawn sets:** the foot, a smooth stone with a plain gold ring, is the same for every pawn in every set. A new set changes only the clothes above it (`foot` and `runestone_robe` in `Tools/pawn_base.py`).
- **Head:** the origin is the centre of the socket. The neck radius is 0.115 so it fits the collar. The head tilts back so the face is readable from the game camera.
- **Commander:** the origin is under the feet.
- **Trap:** the origin is the centre on the tile surface. A pawn can stand in it.
- **Die:** the origin is the centre, the side is 1. At zero rotation: +Y = 1, +Z = 2, +X = 3, -X = 4, -Z = 5, -Y = 6.
- **Board:** the origin is the centre, the top of the tiles is y = 0, tile centres are at whole coordinates from -7 to 7. Seat 0 is at the bottom of the screen (+Z).

## Board nodes

| Node | Position |
| --- | --- |
| `Track_00`–`Track_55` | Track tiles, clockwise. Start tiles are 0 and 28, on `board_four` 0, 14, 28 and 42 |
| `HomeLane_<seat>_0`–`4` | Home lane, in the direction of movement |
| `StartBase_<seat>_0`–`3` | Pedestals in the start base |
| `Home_<seat>_0`–`3` | Places on the podium at the end of the home lane, y = 0.1. The node scale is 0.5: finished pawns stand there at half size |

The green corners have a stone circle for the die roll: a flat floor at y = 0, radius 1.4, centred at (3.6, 0, 3.6) and (-3.6, 0, -3.6) in Godot.

On `board_four` every corner has a start base, so the flat floor for the die is in the middle of it: radius 1, centred 4.5 from both axes. The seats go clockwise. With three players the game paints seat 3 gray.

## Materials

There are no textures. Surface colors and soft shadows are stored in vertex colors.

| Material | Use |
| --- | --- |
| `Painted` | Stone, leather, fur, cloth |
| `Metal` | Gold and steel |
| `PlayerColor` | Set the albedo color to the player's color (pawn base, commander, Chivalry's plume, the plate of the trap) |
| `PlayerColor_0`, `PlayerColor_1`, on `board_four` up to `_3` | The same for each seat on the board |
| `PlayerRune_0`, `PlayerRune_1`, on `board_four` up to `_3` | Signs in the start bases and on the start tiles: set the albedo and emission color to the seat's color |
| `Rune` | Turquoise glow, the same for both players |

The signs are original. Do not replace them with historical runes, because some of those are used as hate symbols.

## Rebuilding and checking

```
blender --background --python Assets/Models/Tools/build_models.py -- [names, default all]
blender --background --python Assets/Models/Tools/check_models.py
blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> <set|game|dice|commander>
```

The build overwrites the `.blend` and `.glb` files, including manual edits made in Blender.

`check_models.py` checks names, materials, the fit of every head, the die size, the die trays and the continuity of the track.
