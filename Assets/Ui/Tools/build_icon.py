"""Builds the icon of the game from its 3D die, with six on top, in a circle of runes.

Android moves and cuts the two layers of an icon, so only a circle in the middle, two thirds of the picture wide, is always seen.
The icon for Windows and the window of the game is the middle of the same picture with cut corners.

Needs `bpy` (Blender as a Python package), Pillow, Node and `npm install` in `pictures/`.
"""
import math
import subprocess
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).parent
ROOT = HERE.parents[2]
MODELS, OUTPUT = ROOT / "Client/Assets/Models", ROOT / "Client/Icon"
sys.path += [str(HERE), str(ROOT / "Assets/Models/Tools")]
from meshkit import RUNE, make_materials  # noqa: E402
from shapes import CYAN, polygon, rune, svg  # noqa: E402

SIZE = 1024
LAYER, WINDOW = 432, 512  # sizes of the files
SEEN = (171, 171, 853, 853)  # the part of the picture that a launcher shows


def load(name, materials):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELS / f"{name}.glb"))
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        if o.type == "MESH":
            for slot in o.material_slots:
                slot.material = next(m for m in materials if m.name.startswith(slot.material.name.split(".")[0]))
            o.data.color_attributes[0].name = "Col"
    return new


def aim(o, at, target):
    bpy.context.collection.objects.link(o)
    o.location = at
    o.rotation_euler = (target - at).to_track_quat("-Z", "Y").to_euler()


def render_die(file):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    middle, height, tilt = Vector((0, 0, 0)), 3.55, .52  # a larger height makes the die smaller
    view = Vector((0, -math.cos(tilt), math.sin(tilt)))
    # Six on top, the number that lets a pawn out of the base. The die leans a little, as if it were still rolling.
    turn = Matrix.Rotation(math.radians(10), 4, view) @ Matrix.Rotation(math.radians(40), 4, "Z") @ Matrix.Rotation(math.pi, 4, "X")
    materials = make_materials()
    glow = next(n for n in materials[RUNE].node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    glow.inputs["Emission Strength"].default_value = 1.3
    for o in load("dice", materials):
        if o.parent is None:
            o.matrix_world = turn @ o.matrix_world

    for at, power, size, color in (((-2.4, -2.6, 3.2), 230, 1.4, (1, .90, .74)), ((3.2, -2.2, .4), 80, 2.4, (.62, .55, 1)),
                                   ((2, 2.4, 1.6), 330, 1.2, (1, .50, .24)), ((-2.2, 2.4, .8), 260, 1.2, (1, .36, .45))):
        lamp = bpy.data.lights.new("Lamp", "AREA")
        lamp.energy, lamp.size, lamp.color = power, size, color
        aim(bpy.data.objects.new("Lamp", lamp), middle + Vector(at), middle)

    camera = bpy.data.cameras.new("Camera")
    camera.lens = 85
    distance = height * camera.lens / camera.sensor_width
    seen_by = bpy.data.objects.new("Camera", camera)
    aim(seen_by, middle + distance * view, middle)

    scene, world = bpy.context.scene, bpy.data.worlds.new("World")
    world.use_nodes = True
    sky = world.node_tree.nodes["Background"].inputs
    sky[0].default_value, sky[1].default_value = (.50, .42, .78, 1), .55
    scene.camera, scene.world = seen_by, world
    scene.render.engine, scene.render.film_transparent = "CYCLES", True
    scene.cycles.samples, scene.cycles.use_denoising, scene.cycles.max_bounces = 48, True, 4
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.view_settings.view_transform = "Khronos PBR Neutral"
    scene.render.filepath = str(file)
    bpy.ops.render.render(write_still=True)


def background():
    """A setting sun in the circle of runes, with mountains at the sides."""
    x = y = SIZE / 2
    colors = ((0, "#fff0c4"), (.16, "#ffd08a"), (.27, "#ff9a6a"), (.385, "#d0588c"), (.55, "#74399c"), (1, "#321c58"))
    defs = (f'<radialGradient id="sky" gradientUnits="userSpaceOnUse" cx="{x}" cy="{y}" r="640">'
            + "".join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in colors) + "</radialGradient>"
            '<filter id="glow" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="9"/></filter>'
            '<linearGradient id="fade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#24143f" stop-opacity="0"/>'
            '<stop offset="1" stop-color="#24143f"/></linearGradient>')
    body = f'<rect width="{SIZE}" height="{SIZE}" fill="url(#sky)"/>'
    for i in range(16):
        sides = [math.tau * (i + .5 + side) / 16 for side in (-.24, .24)]
        corners = [(r, a) for r, order in ((190, sides), (900, sides[::-1])) for a in order]
        body += polygon([(x + r * math.cos(a), y + r * math.sin(a)) for r, a in corners], "#ffe2a8", 'opacity=".13"')
    for ridge in ([(0, 720), (115, 585), (215, 715), (300, 665), (420, 790), (512, 810), (512, SIZE), (0, SIZE)],
                  [(SIZE, 710), (915, 575), (810, 715), (730, 660), (610, 790), (512, 810), (512, SIZE), (SIZE, SIZE)]):
        body += polygon(ridge, "#6b2f66")
    body += polygon([(115, 585), (215, 715), (160, 740)], "#a04a70") + polygon([(915, 575), (810, 715), (868, 740)], "#a04a70")
    body += f'<rect y="700" width="{SIZE}" height="{SIZE - 700}" fill="url(#fade)"/>'

    def circle(line, runes, line_width, rune_width):
        rings = "".join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="none" stroke="{line}" stroke-width="{line_width}"/>' for r in (250, 332))
        turns = [math.tau * i / 14 for i in range(14)]
        return rings + "".join(rune(i, x + 291 * math.sin(a), y - 291 * math.cos(a), 22, runes, rune_width, rotation=math.degrees(a))
                               for i, a in enumerate(turns))

    body += f'<g filter="url(#glow)" opacity=".9">{circle(CYAN, CYAN, 10, 18)}</g>' + circle("#c9fff4", "#e6fffa", 6, 11)
    return svg(SIZE, SIZE, body, defs)


def flat(color, alpha):
    layer = Image.new("RGBA", alpha.size, color)
    layer.putalpha(alpha)
    return layer


def with_light(die):
    """A soft dark edge, so that the die stands out, and the glow of its dots."""
    red, green, blue, alpha = die.split()
    dots = ImageChops.multiply(*(ImageChops.subtract(c, red).point(lambda v: 255 * (v > 90)) for c in (green, blue)))
    result = flat("#2a1240", alpha.filter(ImageFilter.GaussianBlur(16)).point(lambda v: v * .75))
    result.alpha_composite(die)
    result.alpha_composite(flat(CYAN, dots.filter(ImageFilter.GaussianBlur(14)).point(lambda v: v * .55)))
    return result


def one_color(die):
    """For the themed icons of Android, which use only the transparency: light parts are full, dark ones are see-through."""
    light = die.convert("RGB").convert("L").point(lambda v: min(255, max(0, (v - 40) * 1.9)))
    return flat("#ffffff", ImageChops.multiply(light, die.getchannel("A")))


def for_window(picture):
    scale = 4
    mask = Image.new("L", (WINDOW * scale,) * 2)
    cut, end = 72 * scale, WINDOW * scale - 1
    ImageDraw.Draw(mask).polygon([(cut, 0), (end - cut, 0), (end, cut), (end, end - cut), (end - cut, end), (cut, end), (0, end - cut), (0, cut)], fill=255)
    icon = picture.crop(SEEN).resize((WINDOW, WINDOW), Image.LANCZOS)
    icon.putalpha(mask.resize((WINDOW, WINDOW), Image.LANCZOS))
    return icon


def main():
    with tempfile.TemporaryDirectory() as folder:
        folder = Path(folder)
        render_die(folder / "die.png")
        (folder / "background.svg").write_text(background())
        subprocess.run(["node", HERE / "pictures/svg_to_png.js", folder / "background.svg", folder / "background.png"], check=True)
        die = Image.open(folder / "die.png").convert("RGBA")
        back = Image.open(folder / "background.png").convert("RGBA")
    front = with_light(die)
    picture = back.copy()
    picture.alpha_composite(front)

    OUTPUT.mkdir(exist_ok=True)
    small = (LAYER, LAYER)
    back.convert("RGB").resize(small, Image.LANCZOS).save(OUTPUT / "android_background.png")
    front.resize(small, Image.LANCZOS).save(OUTPUT / "android_foreground.png")
    one_color(die).resize(small, Image.LANCZOS).save(OUTPUT / "android_monochrome.png")
    for_window(picture).save(OUTPUT / "icon.png")


main()
