"""Renders the pawn and commander icons from the exported models, as 512x512 PNG files.

python3 Assets/Effects/Tools/render_portraits.py [names, default all]      (needs the bpy package, Blender 5.3)
"""
import math
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Vector
from PIL import Image

from paths import ICONS, MODELS, save_texture

SIZE, SAMPLES = 512, 96
PLAYER_COLOR = (0.035, 0.20, 0.85)
RUNE_COLOR = (0.10, 0.85, 0.72)
PAWNS = ("wolf", "jester", "wizard", "poisoner", "trapper", "assassin",
         "inferno", "soul_collector", "chivalry", "famine", "siren")
COMMANDERS = ("oracle",)
# Lowest visible point, as a height above the tile. Lower parts are cut off by the bottom edge.
PAWN_CUT, COMMANDER_CUT = 0.40, 0.95


def material(name):
    """The exported materials keep their colours in the mesh, so they are rebuilt here."""
    mat = bpy.data.materials.new("icon_" + name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    surface = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    if name == "Rune":
        surface.inputs["Base Color"].default_value = (*RUNE_COLOR, 1)
        surface.inputs["Emission Color"].default_value = (*RUNE_COLOR, 1)
        surface.inputs["Emission Strength"].default_value = 0.9
        return mat
    color = nodes.new("ShaderNodeVertexColor")
    color.layer_name = "Col"
    output = color.outputs["Color"]
    if name == "PlayerColor":
        tint = nodes.new("ShaderNodeMix")
        tint.data_type, tint.blend_type = "RGBA", "MULTIPLY"
        tint.inputs["Factor"].default_value = 1
        tint.inputs[7].default_value = (*PLAYER_COLOR, 1)
        links.new(output, tint.inputs[6])
        output = tint.outputs[2]
    links.new(output, surface.inputs["Base Color"])
    surface.inputs["Roughness"].default_value = 0.36 if name == "Metal" else 0.6
    surface.inputs["Metallic"].default_value = 0.35 if name == "Metal" else 0
    return mat


def load(name, materials):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    objects = [item for item in bpy.data.objects if item not in before]
    for item in objects:
        if item.type == "MESH":
            for slot in item.material_slots:
                kind = slot.material.name.split(".")[0]
                if kind not in materials:
                    materials[kind] = material(kind)
                slot.material = materials[kind]
            item.data.color_attributes[0].name = "Col"
    return objects


def light(at, target, power, size, color):
    data = bpy.data.lights.new("Light", "AREA")
    data.energy, data.size, data.color = power, size, color
    item = bpy.data.objects.new("Light", data)
    bpy.context.collection.objects.link(item)
    item.location = at
    item.rotation_euler = (target - Vector(at)).to_track_quat("-Z", "Y").to_euler()


def render(objects, cut, turn, file):
    scene = bpy.context.scene
    root = bpy.data.objects.new("Root", None)
    scene.collection.objects.link(root)
    for item in objects:
        if item.parent is None:
            item.parent = root
    root.rotation_euler = (0, 0, math.radians(turn))
    bpy.context.view_layer.update()

    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = "ORTHO"
    camera.rotation_euler = (math.radians(74), 0, 0)
    bpy.context.view_layer.update()

    # Fit everything above the cut into the picture, as seen by the camera.
    to_camera = camera.matrix_world.inverted()
    points = [to_camera @ (item.matrix_world @ v.co) for item in objects if item.type == "MESH"
              for v in item.data.vertices if (item.matrix_world @ v.co).z > cut]
    left, right = min(p.x for p in points), max(p.x for p in points)
    top = max(p.y for p in points)
    bottom = (to_camera @ Vector((0, 0, cut))).y
    scale = max(right - left, top - bottom) * 1.05
    camera.data.ortho_scale = scale
    top += scale * .02
    camera.location = camera.matrix_world @ Vector(((left + right) / 2, top - scale / 2, 10))

    middle = Vector((0, 0, (cut + top) / 2))
    light((-2.6, -3.4, 4.4), middle, 330, 1.6, (1, .92, .80))
    light((3.4, -2.2, 1.8), middle, 90, 2.5, (.74, .82, 1))
    light((1.4, 3.2, 3.2), middle, 330, 1.4, (.78, .86, 1))
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.55, .58, .78, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = .6
    scene.world = world

    scene.render.engine = "CYCLES"
    scene.cycles.samples, scene.cycles.use_denoising = SAMPLES, True
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    with tempfile.TemporaryDirectory() as folder:
        scene.render.filepath = str(Path(folder) / "icon.png")
        bpy.ops.render.render(write_still=True)
        save_texture(Image.open(scene.render.filepath).convert("RGBA"), file)


def main():
    chosen = sys.argv[1:]
    for name in PAWNS + COMMANDERS:
        if chosen and name not in chosen:
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        materials = {}
        if name in COMMANDERS:
            render(load(f"commander_{name}", materials), COMMANDER_CUT, 12, ICONS / f"commander_{name}.png")
            continue
        base, head = load("pawn_base", materials), load(f"head_{name}", materials)
        socket = next(item for item in base if item.name.startswith("HeadSocket"))
        for item in head:
            if item.parent is None:
                item.parent = socket
        render(base + head, PAWN_CUT, 14, ICONS / f"pawn_{name}.png")


main()
