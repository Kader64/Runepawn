"""Checks the exported .glb files against the contract names and the README rules.

Run:  blender --background --python Assets/Models/Tools/check_models.py
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

MODELS = Path(__file__).resolve().parents[3] / "Client" / "Assets" / "Models"
HEADS = ("wolf", "jester", "wizard", "poisoner", "trapper", "assassin", "inferno", "soul_collector", "chivalry", "famine",
         "siren", "berserker", "snowman", "phoenix", "alchemist", "shaman", "chronomancer", "runemage", "cannoneer", "boatswain",
         "captain")
COMMANDERS = ("oracle", "herald")
# Heads have to be simple, because on a phone they are about 60 pixels wide. These are older than the limit. Do not add new ones.
MOST_TRIANGLES, OLDER_HEADS = 6000, ("siren", "berserker", "cannoneer", "alchemist", "boatswain", "shaman", "famine")
COLLAR_RADIUS, NECK_DEPTH = 0.124, 0.021
SIDES = ("blue", "red", "green", "yellow")
SIGNS = {"SignBase": Vector((-3.5, -3.5)), "SignStart": Vector((-1, -4))}
errors = []


def expect(ok, message):
    if not ok:
        errors.append(message)


def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    bpy.context.view_layer.update()
    mesh = next(o for o in bpy.data.objects if o.type == "MESH" and o.parent is None)
    expect(len(mesh.data.color_attributes) == 1, f"{name}: vertex colours are missing")
    nodes = {o.name: o.matrix_world.translation.copy() for o in bpy.data.objects if o.type == "EMPTY"}
    return mesh, {m.name for m in mesh.data.materials}, nodes


mesh, mats, nodes = load("pawn_base")
expect("PlayerColor" in mats, "pawn_base: no PlayerColor material")
expect("HeadSocket" in nodes, "pawn_base: no HeadSocket node")
expect(max(mesh.dimensions[:2]) <= .94, "pawn_base: wider than a tile")
for head in HEADS:
    mesh, _, _ = load(f"head_{head}")
    mesh.data.calc_loop_triangles()
    expect(head in OLDER_HEADS or len(mesh.data.loop_triangles) <= MOST_TRIANGLES, f"head_{head}: more than {MOST_TRIANGLES} triangles, too detailed for a phone")
    points = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    neck = [p for p in points if p.xy.length <= COLLAR_RADIUS]
    expect(-NECK_DEPTH <= min(p.z for p in neck) < 0, f"head_{head}: the neck does not reach into the collar")
    expect(any(p.z < 0 and p.xy.length > .11 for p in neck), f"head_{head}: no neck ring")
mesh, mats, _ = load("dice")
expect(all(abs(d - 1) < .01 for d in mesh.dimensions), "dice: side is not 1")
for thing in ("trap", "fire"):
    mesh, mats, _ = load(thing)
    expect("PlayerColor" in mats, f"{thing}: no PlayerColor material")
    expect(max(mesh.dimensions[:2]) <= 1, f"{thing}: wider than a tile")
for commander in COMMANDERS:
    _, mats, _ = load(f"commander_{commander}")
    expect("PlayerColor" in mats, f"commander_{commander}: no PlayerColor material")


def expect_tray(mesh, name, at, radius):
    points = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    expect(max(p.z for p in points if (p.xy - Vector(at)).length < radius) < .001, f"{name}: something sticks out where the die lands")


_, _, nodes = load("board")
track = [nodes.get(f"Track_{i:02d}") for i in range(40)]
expect(None not in track, "board: some track tiles are missing")
if None not in track:
    expect(all(abs((track[(i + 1) % 40] - track[i]).length - 1) < .01 for i in range(40)), "board: gap in the track")
    expect(len({(round(p.x), round(p.y)) for p in track}) == 40, "board: overlapping track tiles")

for name in (f"side_{side}" for side in SIDES):
    mesh, _, nodes = load(name)
    expect_tray(mesh, name, (-3.5, -3.5), .4)
    for group, count in (("StartBase", 4), ("Home", 4)):
        expect(all(f"{group}_{k}" in nodes for k in range(count)), f"{name}: {group} needs {count} places")
    for sign, at in SIGNS.items():
        expect(sign in bpy.data.objects and (bpy.data.objects[sign].matrix_world.translation.xy - at).length < .01, f"{name}: no {sign} in its place")
    if None not in track and all(f"Home_{k}" in nodes for k in range(4)):
        for quarter in range(4):
            turn = Matrix.Rotation(-quarter * math.pi / 2, 4, "Z")
            path = [track[(10 * quarter + 38) % 40]] + [turn @ nodes[f"Home_{k}"] for k in reversed(range(4))]
            expect(all(abs((b - a).xy.length - 1) < .01 for a, b in zip(path, path[1:])), f"{name}: home does not meet the track")
mesh, _, _ = load("side_grove")
expect_tray(mesh, "side_grove", (-2.9, -2.9), .8)

print("\n".join(f"FAIL {e}" for e in errors) or "All model checks passed")
sys.exit(1 if errors else 0)
