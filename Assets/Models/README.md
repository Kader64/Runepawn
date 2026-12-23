# Models

3D models for Runepawn. This module has no code dependencies on other modules.

## Pawns

A pawn is one shared base per set plus an interchangeable head. Set in progress: `Runestone`.

| File | Root node | Contents |
| --- | --- | --- |
| `base_runestone` | `Base_Runestone` | Plinth, cloak, collar and the `HeadSocket` node |
| `head_wolf` | `Head_Wolf` | Wolf head |

Sources are in `Assets/Models/Pawns/Runestone/*.blend` (Blender 5.3). Exports for the game are in `Client/Assets/Models/Pawns/Runestone/*.glb`, because Godot only sees files inside its own project.

### Rules for every head

- The origin is the centre of the socket. Attach the head as a child of `HeadSocket` with no offset, rotation or scale.
- The neck radius is 0.115, so it fits inside the collar.
- One unit is one board tile. The front is +Z in Godot (-Y in Blender).
- Heads tilt back slightly so the face is readable from the game camera.

### Materials

There are no textures. Surface colours and soft shadows are stored in vertex colours.

| Material | Use |
| --- | --- |
| `M_Painted` | Painted surfaces: stone, leather, fur |
| `M_Metal` | Gold trim |
| `M_Player` | Player colour: set the albedo colour |
| `M_Rune` | Glowing signs: set the albedo and emission colour |

## Rebuilding

```
blender --background --python Assets/Models/Tools/build_pawns.py
blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> hero
```

The build overwrites the `.blend` and `.glb` files, including manual edits made in Blender.
