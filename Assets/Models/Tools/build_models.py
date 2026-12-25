"""Builds the models and saves them as .blend (source) and .glb (game export).

Run:  blender --background --python Assets/Models/Tools/build_models.py -- [names, default all]
Units: 1 = side of a board tile. Front of a figure: -Y in Blender (+Z in Godot).
"""
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).parent))
from board import build_board  # noqa: E402
from commander import build_herald, build_oracle  # noqa: E402
from dice import build_dice  # noqa: E402
from fire import build_fire  # noqa: E402
from heads import HEADS  # noqa: E402
from meshkit import make_materials  # noqa: E402
from more_heads import MORE_HEADS  # noqa: E402
from pawn_base import build_base  # noqa: E402
from pirate_heads import PIRATE_HEADS  # noqa: E402
from rune import build_rune  # noqa: E402
from set_heads import SET_HEADS  # noqa: E402
from sides import SIDES  # noqa: E402
from trap import build_trap  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
SOURCES = ROOT / "Assets" / "Models"
EXPORTS = ROOT / "Client" / "Assets" / "Models"  # must stay inside the Godot project

# File names follow Runepawn.Contracts.Assets.ModelNames.
MODELS = {"pawn_base": build_base, "board": build_board, "dice": build_dice, "trap": build_trap, "rune": build_rune, "fire": build_fire, "commander_oracle": build_oracle,
          "commander_herald": build_herald,
          **{f"side_{name}": build for name, build in SIDES.items()}, **{f"head_{name}": build for name, build in {**HEADS, **MORE_HEADS, **SET_HEADS, **PIRATE_HEADS}.items()}}


def save(obj, name):
    for o in bpy.data.objects:
        o.select_set(o == obj or o.parent == obj)
    bpy.ops.export_scene.gltf(filepath=str(EXPORTS / f"{name}.glb"), use_selection=True, export_yup=True,
                              export_vertex_color="MATERIAL", export_apply=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCES / f"{name}.blend"), compress=True)
    obj.data.calc_loop_triangles()
    print(f"{name}: {len(obj.data.loop_triangles)} triangles, size {tuple(round(d, 3) for d in obj.dimensions)}")


def main():
    names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    EXPORTS.mkdir(parents=True, exist_ok=True)
    for name in names or MODELS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        mats = make_materials()
        save(MODELS[name](mats), name)


main()
