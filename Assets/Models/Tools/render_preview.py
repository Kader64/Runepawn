"""Renders previews from the exported .glb files, i.e. what the game will load.

blender --background --python Assets/Models/Tools/render_preview.py -- <output dir> <hero|turn|parts|board> [samples]
"""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from meshkit import make_materials, srgb  # noqa: E402

PAWNS = Path(__file__).resolve().parents[3] / "Client" / "Assets" / "Models" / "Pawns" / "Runestone"
BLUE, RED = (0.035, 0.20, 0.85), (0.80, 0.035, 0.045)


def load(name, mats):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(PAWNS / f"{name}.glb"))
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
    base = load("base_runestone", mats)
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


def stage(res, cam, look, lens, samples, floor=0.0):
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
    light((-2.6, -3.2, 4.2), 300, 1.6, (1, .90, .76))
    light((3.4, -1.6, 2.2), 60, 2.5, (.70, .82, 1))
    light((1.2, 3.4, 3.0), 170, 1.5, (.80, .88, 1))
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
    if shot == "hero":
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
