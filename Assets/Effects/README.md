# Effects

Effect scenes and sounds for Runepawn. The game files contain no code. The module implements the names from `Shared/Contracts/Assets/AssetNames.cs` (`AssetFolders`, `EffectNames`, `SoundNames`).

| Folder in `Client/Assets/` | Contents |
| --- | --- |
| `Effects/<name>.tscn` | 33 effect scenes, with their textures in `Textures/` |
| `Sounds/<name>.wav` | One sound for every effect except the `status_*` loops, under the same name, and the sounds without a scene: `button_press`, `match_found`, `pawn_enter_home`, `player_joined`, `turn_start`, `victory`, `defeat` and `level_up` |

## Playing an effect

1. Instantiate the scene, set its position to the centre of the tile at the surface (y = 0) and add it to the tree. It starts by itself.
2. Play the sound with the same name on the `Effects` bus. Scenes contain no sound, so that one event with two scenes, like Teleport, is heard once.
3. The scene calls `queue_free` at the end. Nothing has to be cleaned up, except the lasting effects below.

Scenes look the same from both sides of the board and do not use the player's color. The key moment is the best time to show, hide or move the pawn.

The root node of every `ability_*` and `commander_*` scene describes itself in its metadata, so that playing a new effect needs no new code:

| Metadata | Type | Meaning |
| --- | --- | --- |
| `moment` | float | Seconds from the start to the key moment |
| `place` | string | `pawn`: the pawn that uses the ability. `target`: its target. `both`: both pawns |

| Effect | Position | Length | Key moment |
| --- | --- | --- | --- |
| `pawn_move` | Tile the pawn lands on | 0.7 s | 0 s |
| `pawn_capture` | Tile where the pawn was captured | 1.4 s | 0.1 s, pawn disappears |
| `pawn_leave_base` | Start tile | 1.5 s | 0.42 s, pawn appears |
| `ability_scent` | The Wolf, when it gets the bonus | 1.2 s | 0 s |
| `ability_fools_immunity` | The Jester, when an ability is blocked | 1.3 s | 0.15 s |
| `ability_teleport` | Both swapped pawns | 1.5 s | 0.52 s, pawns change places |
| `ability_toxic_shot` | The target; the dart flies in inside the scene | 1.7 s | 0.3 s, the dart hits |
| `ability_place_trap` | Tile with the trap, for both players | 1.5 s | 0.36 s, the trap snaps |
| `ability_backstab` | Where the Assassin vanishes and where it lands | 1.2 s | 0.1 s |
| `ability_eternal_flame` | The pawn that stops on a burning tile | 1.7 s | 0.1 s, the fire bursts out |
| `ability_soul_harvest` | The Soul Collector, when it gets its extra roll | 1.7 s | 0.85 s, it swallows the souls |
| `ability_charge` | Tile the Cavalry charges from | 1.2 s | 0.1 s, the pawn may start moving |
| `ability_starvation` | The Famine, when it enters home | 2.1 s | 0.55 s, the wheat withers and the pawns disappear |
| `ability_call_of_the_sea` | The Siren, when it pulls | 1.9 s | 0.3 s, the pulled pawns start moving; the waves run in until 1.3 s |
| `dice_roll` | Where the die lands, from the start of the roll | 1.5 s | Bounces at 0.18, 0.54 and 0.9 s |
| `ability_rage` | The Berserker | 1.5 s | 0.3 s, `status_bleeding` may start |
| `ability_snowball` | The target; the snowball flies in inside the scene | 1.6 s | 0.35 s, the snowball hits and `status_stunned` may start |
| `ability_rebirth` | The start tile of the Phoenix | 1.3 s | 0.7 s, the pawn appears in the flames |
| `ability_brew` | The Alchemist | 1.7 s | 0.65 s, the potion is ready |
| `ability_ancestral_spirits` | The Shaman, when another pawn of its owner is captured | 1.6 s | 0.55 s, the spirits join and the speed is ready |
| `ability_turn_back_time` | The target | 1.6 s | 0.6 s, the pawn starts moving back |
| `ability_rune_of_protection` | The target | 1.5 s | 0.45 s, the signs close under the pawn and `status_shield` may start |
| `ability_cannonball` | The target; the ball flies in inside the scene | 1.6 s | 0.35 s, the ball hits, the pawn starts moving back and `status_stunned` may start |
| `ability_grappling_hook` | The target; the hook comes in inside the scene | 1.4 s | 0.4 s, the hook holds the pawn, which starts moving |
| `ability_forward_order` | The target | 1.5 s | 0.4 s, the arrows pass through the pawn and the speed is ready |
| `commander_oracle` | The die, before the second roll | 1.6 s | 0.45 s, the die may start rolling |
| `commander_herald` | The die, before a guaranteed six | 1.8 s | 0.55 s, the die may start rolling |
| `dice_lucky` | The die, from the start of a roll that is a guaranteed six, together with `dice_roll` | 2.4 s | 0.9 s, the die lands |
| `confetti` | Home of a player who got a place, and the home of the winner at the end | 2.4 s | At once |

## Lasting effects

A `status_*` scene shows an effect that stays on a pawn. All characters share them, so that players learn one color for each effect. Add the scene as a child of the pawn and free it when the effect ends: it loops and does not free itself. It has no sound and no metadata.

| Effect | Color | Look |
| --- | --- | --- |
| `status_stunned` | Gold `#e0a010` | Ring and three stars around the head |
| `status_shield` | Light blue `#6fd0ff` | Ring and bubble |
| `status_bleeding` | Red `#ff3b30` | Dark red glow on the ground and falling drops. No ring, because a red ring means a pawn that can be aimed at |
| `status_poison` | Green `#7bd957` | Glow on the ground and rising bubbles. No ring, because a green ring means a pawn that can move |

The icons `Client/Assets/Ui/effect_<id>.svg` use the same colors: `stunned`, `shield`, `bleeding`, `poison`, `extra_roll`, `speed`, `slowed` and `renewal`.

`button_press` is the click of every button in the game.

## Preview

Open `Client/Tests/Effects/effect_preview.tscn` in Godot and press F6. It plays every effect with its sound on the real board. From the command line, optionally with one effect only:

```
godot --path Client res://Tests/Effects/effect_preview.tscn -- --effect=pawn_capture
```

Adding `--write-movie /path/preview.avi --fixed-fps 30` before the scene saves a film with sound.

## Rebuilding

Everything is generated by the scripts in `Tools/`, in Python 3.13. Running a script overwrites its files, including changes made in the Godot editor.

| Script | Builds | Needs |
| --- | --- | --- |
| `build_textures.py` | Effect textures | `numpy`, `pillow` |
| `build_effects.py` | Effect scenes | |
| `build_sounds.py [names]` | Sounds | `numpy` |

After adding a file, import the project in Godot and commit the `.import` file.

Effects use `CPUParticles3D` with few particles, so they need no compute shaders on the phone.

## Origin

All files are original and made by the scripts in this repository: shapes are drawn in code and sounds are synthesized from sine waves and noise. No outside assets or recordings are used. The signs on the magic circle are invented. Do not replace them with historical runes, because some of those are used as hate symbols.

## Tests

`Tests/Client.Tests/Effects` compares the files with the contract names. `Client/Tests/Effects` runs in the engine and checks that every scene has no script, plays all its parts and frees itself, and that sounds load.
