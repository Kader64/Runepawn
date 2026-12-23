"""Checks the exported .glb files against the contract names and the README rules.

Run:  blender --background --python Assets/Models/Tools/check_models.py
"""
import sys
from pathlib import Path

import bpy
from mathutils import Vector

MODELS = Path(__file__).resolve().parents[3] / "Client" / "Assets" / "Models"
HEADS = ("wolf", "jester", "wizard", "poisoner", "trapper", "assassin", "inferno", "soul_collector", "chivalry", "famine",
         "siren")
COLLAR_RADIUS, NECK_DEPTH = 0.124, 0.021
errors = []


def expect(ok, message):
    if not ok:
        errors.append(message)


def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    bpy.context.view_layer.update()
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    expect(len(mesh.data.color_attributes) == 1, f"{name}: vertex colours are missing")
    nodes = {o.name: o.matrix_world.translation.copy() for o in bpy.data.objects if o.type == "EMPTY"}
    return mesh, {m.name for m in mesh.data.materials}, nodes


mesh, mats, nodes = load("pawn_base")
expect("PlayerColor" in mats, "pawn_base: no PlayerColor material")
expect("HeadSocket" in nodes, "pawn_base: no HeadSocket node")
expect(max(mesh.dimensions[:2]) <= .94, "pawn_base: wider than a tile")
for head in HEADS:
    mesh, _, _ = load(f"head_{head}")
    points = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    neck = [p for p in points if p.xy.length <= COLLAR_RADIUS]
    expect(-NECK_DEPTH <= min(p.z for p in neck) < 0, f"head_{head}: the neck does not reach into the collar")
    expect(any(p.z < 0 and p.xy.length > .11 for p in neck), f"head_{head}: no neck ring")
mesh, mats, _ = load("dice")
expect(all(abs(d - 1) < .01 for d in mesh.dimensions), "dice: side is not 1")
mesh, mats, _ = load("trap")
expect("PlayerColor" in mats, "trap: no PlayerColor material")
expect(max(mesh.dimensions[:2]) <= 1, "trap: wider than a tile")
_, mats, _ = load("commander_oracle")
expect("PlayerColor" in mats, "commander_oracle: no PlayerColor material")

mesh, mats, nodes = load("board")
for x, y in ((3.6, -3.6), (-3.6, 3.6)):
    top = max((mesh.matrix_world @ v.co).z for v in mesh.data.vertices
              if ((mesh.matrix_world @ v.co).xy - Vector((x, y))).length < 1.38)
    expect(abs(top) < .01, f"board: die tray at {x}, {y} is not flat")
expect({"PlayerColor_0", "PlayerColor_1", "PlayerRune_0", "PlayerRune_1"} <= mats, "board: player materials are missing")
track = [nodes.get(f"Track_{i:02d}") for i in range(56)]
expect(None not in track, "board: some track tiles are missing")
if None not in track:
    for i in range(56):
        step = track[(i + 1) % 56] - track[i]
        expect(abs(step.length - 1) < .01, f"board: gap after tile {i}")
    expect(len({(round(p.x), round(p.y)) for p in track}) == 56, "board: overlapping track tiles")
    for seat, start in enumerate((0, 28)):
        lane = [nodes[f"HomeLane_{seat}_{k}"] for k in range(5)]
        path = [track[(start + 54) % 56]] + lane
        expect(all(abs((b - a).length - 1) < .01 for a, b in zip(path, path[1:])), f"board: broken home lane {seat}")
        for group in ("StartBase", "Home"):
            expect(all(f"{group}_{seat}_{k}" in nodes for k in range(4)), f"board: {group}_{seat} needs 4 places")

print("\n".join(f"FAIL {e}" for e in errors) or "All model checks passed")
sys.exit(1 if errors else 0)
