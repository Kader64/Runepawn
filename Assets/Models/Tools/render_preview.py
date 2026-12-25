"""Renders previews from the exported .glb files, i.e. what the game will load.

blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> <set|completed|pirates|new|next|next_sides|new_game|new_sides|sides|game|home|trap|traps|corner|enemy|dice|commander|herald|hero|turn|parts|board> [samples]
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from meshkit import PLAYER_BLUE as BLUE, PLAYER_RED as RED, make_materials, srgb  # noqa: E402

MODELS = Path(__file__).resolve().parents[3] / "Client" / "Assets" / "Models"

HEAD_NAMES = ("wolf", "jester", "wizard", "poisoner", "trapper", "assassin")
NEXT_HEADS = ("berserker", "snowman", "phoenix", "alchemist")
SET_HEADS = ("shaman", "chronomancer", "runemage")
PIRATE_HEADS = ("trapper", "cannoneer", "boatswain")
NEW_HEADS = ("inferno", "soul_collector", "chivalry", "famine", "siren")


def load(name, mats):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        if o.type == "MESH":
            for slot in o.material_slots:
                base = slot.material.name.split(".")[0]
                slot.material = next(m for m in mats if m.name.startswith(base))
            attr = o.data.color_attributes[0]
            attr.name = "Col"
    return new


def pawn(head, mats, at=(0, 0, 0), turn=0, lift=0):
    root = bpy.data.objects.new("Pawn", None)
    bpy.context.collection.objects.link(root)
    base = load("pawn_base", mats)
    socket = next(o for o in base if o.name.startswith("HeadSocket"))
    for o in base:
        if o.parent is None:
            o.parent = root
    if head:
        for o in load(f"head_{head}", mats):
            if o.parent is None:
                o.parent = socket
                o.location.z += lift
    root.location, root.rotation_euler = at, (0, 0, math.radians(turn))
    return root


def load_board(sides=("blue", "grove", "red", "grove")):
    """The board with its sides, clockwise from the bottom. Returns the places of the pawns, e.g. Track_05 or Home_<side>_0."""
    mats, spots = make_materials(), {}
    objects = load("board", mats)
    bpy.context.view_layer.update()
    spots.update({o.name: o.matrix_world.translation.copy() for o in objects if o.type == "EMPTY"})
    for quarter, name in enumerate(sides):
        objects = load(f"side_{name}", mats)
        root = next(o for o in objects if o.parent is None)
        root.rotation_mode, root.rotation_euler = "XYZ", (0, 0, -quarter * math.pi / 2)
        for o in objects:
            if o.name.startswith("Sign"):
                o.rotation_mode, o.rotation_euler = "XYZ", (0, 0, quarter * math.pi / 2)
        bpy.context.view_layer.update()
        for o in objects:
            if o.type == "EMPTY":
                group, place = o.name.split(".")[0].split("_")
                spots[f"{group}_{quarter}_{place}"] = o.matrix_world.translation.copy()
    return spots


def plain(name, color, rough=.8):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*color, 1)
    p.inputs["Roughness"].default_value = rough
    return m


def light(at, power, size, color):
    d = bpy.data.lights.new("L", "AREA")
    d.energy, d.size, d.color = power, size, color
    o = bpy.data.objects.new("L", d)
    bpy.context.collection.objects.link(o)
    o.location = at
    o.rotation_euler = (Vector((0, 0, .5)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()


def stage(res, cam, look, lens, samples, floor=0.0, power=1):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising = samples, True
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = "Khronos PBR Neutral"
    w = bpy.data.worlds.new("W")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.42, .52, .75, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .55
    sc.world = w
    light(Vector((-2.6, -3.2, 4.2)) * power ** .5, 300 * power, 1.6 * power ** .5, (1, .90, .76))
    light(Vector((3.4, -1.6, 2.2)) * power ** .5, 60 * power, 2.5 * power ** .5, (.70, .82, 1))
    light(Vector((1.2, 3.4, 3.0)) * power ** .5, 170 * power, 1.5 * power ** .5, (.80, .88, 1))
    c = bpy.data.objects.new("C", bpy.data.cameras.new("C"))
    bpy.context.collection.objects.link(c)
    c.location, c.data.lens = cam, lens
    c.rotation_euler = (Vector(look) - Vector(cam)).to_track_quat("-Z", "Y").to_euler()
    sc.camera = c
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, floor))
    bpy.context.object.data.materials.append(plain("ground", srgb("#6f7fa6")))


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out, shot, samples = Path(args[0]), args[1], int(args[2]) if len(args) > 2 else 64
    bpy.ops.wm.read_factory_settings(use_empty=True)
    blue, red = make_materials(BLUE, "_b"), make_materials(RED, "_r")
    if shot == "set":
        for i, name in enumerate(HEAD_NAMES):
            pawn(name, blue if i < 3 else red, at=((i % 3 - 1) * 1.32, 2.4 - 2.4 * (i // 3), 0), turn=(1 - i % 3) * -10)
        stage((1600, 1500), (0, -7.4, 7.4), (0, 1.15, .55), 78, samples)
    elif shot in ("new", "new_sides"):
        for i, name in enumerate(NEW_HEADS):
            row, col = (0, i - 1) if i < 3 else (1, i - 3.5)
            turn = col * -10 if shot == "new" else (90, 150, 180, 90, 150)[i]
            pawn(name, blue if i % 2 else red, at=(col * 1.42, 2.4 - 2.4 * row, 0), turn=turn)
        stage((1600, 1500), (0, -7.4, 7.4), (0, 1.15, .55), 76, samples)
    elif shot in ("completed", "pirates"):
        for i, name in enumerate(SET_HEADS if shot == "completed" else PIRATE_HEADS):
            for row, (mats, turn) in enumerate(((blue, (1 - i) * -14), (red, 150))):
                pawn(name, mats, at=((i - 1) * 1.55, 2.4 - 2.4 * row, 0), turn=turn)
        for x, mats in ((-.78, blue), (.78, red)) if shot == "completed" else ():
            for o in load("rune", mats):
                o.location = (x, 1.2, 0)
        stage((1700, 1600), (0, -7.4, 7.4), (0, 1.25, .62), 74, samples)
    elif shot == "next":
        for i, name in enumerate(NEXT_HEADS):
            pawn(name, blue if i % 2 else red, at=((i % 2 - .5) * 1.6, 2.4 - 2.4 * (i // 2), 0), turn=(.5 - i % 2) * 20)
        stage((1600, 1600), (0, -7.4, 7.4), (0, 1.2, .62), 92, samples)
    elif shot == "next_sides":
        for i, name in enumerate(NEXT_HEADS):
            pawn(name, blue, at=((i % 2 - .5) * 1.6, 2.4 - 2.4 * (i // 2), 0), turn=(90, 150)[i % 2])
        stage((1600, 1600), (0, -7.4, 7.4), (0, 1.2, .62), 92, samples)
    elif shot == "sides":
        for i, name in enumerate(HEAD_NAMES):
            pawn(name, blue, at=((i % 3 - 1) * 1.5, 1.7 - 1.7 * (i // 3), 0), turn=90 if i % 2 else 150)
        stage((1600, 1500), (0, -7.6, 5.4), (0, .85, .62), 66, samples)
    elif shot == "trap":
        for x, mats, turn in ((-.62, blue, 20), (.62, red, 70)):
            for o in load("trap", mats):
                o.rotation_mode = "XYZ"
                o.location, o.rotation_euler = (x, 0, 0), (0, 0, math.radians(turn))
        stage((1400, 800), (0, -4.6, 3.6), (0, 0, .05), 84, samples)
    elif shot == "game":
        spots = load_board()
        for spot, name, mats, turn in (
                ("StartBase_0_0", "jester", blue, 0), ("StartBase_0_3", "trapper", blue, 0), ("Track_04", "wolf", blue, 0),
                ("Track_37", "wizard", blue, 0), ("StartBase_2_1", "poisoner", red, 0), ("StartBase_2_2", "wizard", red, 0),
                ("Track_08", "assassin", red, 0), ("HomeLane_2_2", "trapper", red, 0)):
            pawn(name, mats, at=spots[spot], turn=turn)
        for spot, name, mats in (("Home_0_0", "poisoner", blue), ("Home_0_1", "assassin", blue), ("Home_2_0", "wolf", red)):
            pawn(name, mats, at=spots[spot]).scale = (.5,) * 3
        for o in load("dice", blue):
            o.location, o.rotation_euler = (3.25, -3.25, .575), (0, 0, .5)
            o.scale = (1.15,) * 3
        stage((1080, 1500), (0, -21.5, 25), (0, -.6, 0), 62, samples, floor=-.8, power=9)
    elif shot == "new_game":
        spots = load_board()
        for spot, name, mats in (("Track_02", "inferno", blue), ("Track_05", "soul_collector", blue), ("HomeLane_0_2", "chivalry", blue),
                                 ("Track_42", "famine", red), ("Track_44", "siren", red), ("Track_40", "chivalry", red)):
            pawn(name, mats, at=spots[spot])
        stage((1200, 1300), (0, -15.5, 15), (0, -2.6, .3), 66, samples, floor=-.8, power=6)
    elif shot in ("traps", "corner", "enemy"):
        spots = load_board()
        for spot, mats in (("Track_02", blue), ("Track_46", red), ("Track_44", blue), ("Track_42", red)):
            for o in load("trap", mats):
                o.location = spots[spot]
        pawn("trapper", blue, at=spots["Track_44"])
        pawn("wolf", blue, at=spots["StartBase_0_3"])
        if shot == "traps":
            stage((1200, 1000), (0, -12.5, 7.5), (0, -4.4, .1), 78, samples, floor=-.8, power=5)
        elif shot == "enemy":
            pawn("poisoner", red, at=spots["StartBase_2_1"])
            stage((1300, 1000), (3.9, -3.0, 9.5), (3.9, 4.4, 0), 56, samples, floor=-.8, power=6)
        else:
            stage((1300, 1200), (-3.6, -14.5, 11), (-3.6, -4.3, 0), 62, samples, floor=-.8, power=6)
    elif shot == "home":
        spots = load_board()
        for i, name in enumerate(("wolf", "jester", "wizard", "trapper")):
            pawn(name, blue, at=spots[f"Home_0_{i}"]).scale = (.5,) * 3
        for i, name in enumerate(("poisoner", "assassin", "wolf")):
            pawn(name, red, at=spots[f"Home_2_{i}"]).scale = (.5,) * 3
        pawn("trapper", red, at=spots["Track_04"])
        pawn("jester", red, at=spots["Track_16"])
        stage((1200, 1100), (0, -8.5, 9), (0, -.1, .1), 62, samples, floor=-.8, power=3)
    elif shot == "dice":
        for i, turn in enumerate(((0, 0, .5), (math.pi / 2, 0, .4), (math.pi, .0, .9))):
            for o in load("dice", blue):
                o.rotation_mode = "XYZ"
                o.location, o.rotation_euler = (i * 1.6 - 1.6, 0, .53), turn
        stage((1500, 800), (0, -6.0, 4.2), (0, 0, .45), 66, samples)
    elif shot in ("commander", "herald"):
        for x, turn, mats in ((-.85, 20, blue), (.95, 150, red)):
            for o in load("commander_oracle" if shot == "commander" else "commander_herald", mats):
                o.rotation_mode = "XYZ"
                o.location, o.rotation_euler = (x, 0, 0), (0, 0, math.radians(turn))
        stage((1500, 1300), (0, -7.6, 3.4), (0, 0, 1.02), 80, samples)
    elif shot == "hero":
        pawn("wolf", blue, turn=28)
        stage((1200, 1400), (0, -4.1, 2.3), (0, 0, .62), 82, samples)
    elif shot == "turn":
        for i, (t, m) in enumerate(((0, blue), (90, blue), (180, blue))):
            pawn("wolf", m, at=(i * 1.15 - 1.15, 0, 0), turn=t)
        stage((1800, 960), (0, -6.2, 2.9), (0, 0, .58), 68, samples)
    elif shot == "parts":
        pawn(None, red, at=(-.62, 0, 0), turn=0)
        pawn("wolf", red, at=(.62, 0, 0), turn=-20, lift=.28)
        stage((1500, 1300), (0, -5.6, 2.7), (0, 0, .70), 78, samples)
    elif shot == "board":
        a, b = plain("t1", srgb("#d9c69a")), plain("t2", srgb("#c3ab7c"))
        for x in range(-4, 5):
            for y in range(-4, 7):
                bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, -.1), scale=(.96, .96, .2))
                o = bpy.context.object
                m = o.modifiers.new("b", "BEVEL")
                m.width, m.segments = .04, 2
                o.data.materials.append(a if (x + y) % 2 else b)
        for x, y, m, t in ((-1, -1, blue, 0), (1, 0, blue, 25), (0, 2, red, 0), (-2, 1, red, -20), (2, 3, red, 180), (-1, 4, blue, 90)):
            pawn("wolf", m, at=(x, y, 0), turn=t)
        stage((1080, 1500), (0, -8.2, 10.2), (0, 1.0, .2), 72, samples, floor=-.12)
    bpy.context.scene.render.filepath = str(out / f"{shot}.png")
    bpy.ops.render.render(write_still=True)


main()
