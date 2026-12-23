"""Builds the pawn base and heads and saves them as .blend and .glb.

Run:  blender --background --python Assets/Models/Tools/build_pawns.py
Units: 1 = side of a board tile. Pawn front: -Y in Blender (+Z in Godot).
"""
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).parent))
from meshkit import (GLYPHS, METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, ball, frame, glyph,  # noqa: E402
                     lathe, loft, make_materials, mix, srgb, tube, tuft)

ROOT = Path(__file__).resolve().parents[3]
SOURCES = ROOT / "Assets" / "Models"  # .blend
EXPORTS = ROOT / "Client" / "Assets" / "Models"  # .glb, must stay inside the Godot project
SET_NAME = "Runestone"
SOCKET_Z = 0.64  # height of the head mounting point above the tile
NECK_RADIUS = 0.115  # the neck of every head must fit inside the collar

GOLD = srgb("#f2b63c")
STONE = srgb("#8d93a8")
STONE_DARK = srgb("#3a3f57")
LEATHER = srgb("#94623c")


def polar(r, a, z):
    """Angle 0 is the front (-Y) and grows towards +X."""
    return Vector((r * math.sin(a), -r * math.cos(a), z))


def build_base(mats):
    b = Builder(f"Base_{SET_NAME}", mats)
    rng = random.Random(3)
    # Plinth: eight stones, each with a glowing sign on a slope visible from above.
    b.add(*lathe([(.40, 0), (.40, .05), (.33, .115), (.05, .115)], 24), PAINTED, STONE_DARK)
    count = len(GLYPHS)
    for i in range(count):
        mid, half = 2 * math.pi * i / count, math.pi / count - .035
        lift = rng.uniform(-.004, .006)
        section = [(.22, .0), (.445, .0), (.45, .05), (.345, .145 + lift), (.22, .145 + lift)]
        verts, faces, n = [], [], len(section)
        for s in range(4):
            a = mid - half + 2 * half * s / 3
            verts += [polar(r, a, z) for r, z in section]
        for s in range(3):
            for k in range(n):
                t = (k + 1) % n
                faces.append((s * n + k, s * n + t, s * n + n + t, s * n + n + k))
        faces += [tuple(range(n)), tuple(3 * n + k for k in range(n))]
        tint = mix(STONE, srgb("#a9a4b4"), rng.random())
        b.add(verts, faces, PAINTED,
              lambda c, tint=tint: mix(mix(tint, STONE_DARK, .55), tint, c.z / .10),
              bevel=.012, sharp=50)
        slope = (polar(.095, mid, 0) + Vector((0, 0, .105))).normalized()
        at = polar(.3975, mid, .0975 + lift / 2)
        up = polar(-1, mid, 1)
        b.add(*glyph(i, .044, .0145, .0035), PAINTED, srgb("#23263a"), matrix=frame(at, slope, up))
        b.add(*glyph(i, .042, .0078, .0075), RUNE, WHITE, matrix=frame(at, slope, up))
    b.add(*lathe([(.30, .13), (.335, .14), (.335, .165), (.31, .178), (.1, .178)], 32), METAL, GOLD)

    # Tunic under the cloak and a belt with a gem.
    b.add(*lathe([(.262, .17), (.205, .28), (.168, .40), (.150, .50), (.125, .61)], 24), PAINTED,
          lambda c: mix(srgb("#6b4429"), LEATHER, (c.z - .17) / .25))
    b.add(*lathe([(.165, .345), (.192, .352), (.184, .398), (.15, .405)], 24), PAINTED, srgb("#2c1c14"))
    buckle = Matrix.Translation((0, -.200, .372)) @ Matrix.Rotation(math.radians(80), 4, "X")
    b.add(*lathe([(.052, -.012), (.056, .008), (.046, .017), (.036, .012)], 8), METAL, GOLD, matrix=buckle)
    b.add(*lathe([(.034, .0), (.034, .014), (.017, .026)], 8), RUNE, WHITE, sharp=20, matrix=buckle)

    # Cloak in the player colour: folds at the hem, open at the front.
    cols, rows = 56, 7

    def cloak(u, v, push=0.0):
        gap = .50 - .24 * v
        a = gap + (2 * math.pi - 2 * gap) * u
        r = .148 + .165 * (1 - v) ** 1.5 + .020 * (1 - v) * math.cos(10 * a) + push
        return polar(r, a, .185 + .40 * v)

    verts = [cloak(c / cols, r / rows) for r in range(rows + 1) for c in range(cols + 1)]
    w = cols + 1
    faces = [(r * w + c, r * w + c + 1, r * w + w + c + 1, r * w + w + c)
             for r in range(rows) for c in range(cols)]
    b.add(verts, faces, PLAYER, lambda c: mix((.42,) * 3, (.95,) * 3, (c.z - .18) / .36), solid=.02, sharp=60)
    edge = [cloak(0, 1 - i / rows) for i in range(rows)] + [cloak(c / cols, 0) for c in range(cols + 1)] \
        + [cloak(1, i / rows) for i in range(1, rows + 1)]
    b.add(*tube(edge, .0155, 5), METAL, GOLD, sharp=80)

    # Shoulder cape with a scalloped edge.
    seg, teeth = 48, 8

    def scallop(a):
        return abs(math.sin(teeth * a / 2))

    def mantle(a, i):
        return 1 + (.05 * scallop(a) if i == 0 else 0), (-.055 * scallop(a) if i == 0 else 0)

    v, f = lathe([(.262, .488), (.245, .535), (.200, .585), (.135, .615)], seg, mantle)
    b.add(v, f[:-2], PLAYER, lambda c: mix((.8,) * 3, WHITE, (c.z - .45) / .12), solid=.02, sharp=60)
    rim = []
    for s in range(seg):
        a = 2 * math.pi * s / seg
        k, dz = mantle(a, 0)
        rim.append(polar(.262 * k, a, .488 + dz))
    b.add(*tube(rim, .0135, 5, closed=True), METAL, GOLD, sharp=80)

    # Collar with the head socket.
    b.add(*lathe([(.140, .590), (.172, .602), (.178, .628), (.160, .650), (.128, .650), (.124, .625), (.02, .622)], 28),
          METAL, GOLD)
    obj = b.finish()
    socket = bpy.data.objects.new("HeadSocket", None)
    bpy.context.collection.objects.link(socket)
    socket.empty_display_size = .1
    socket.location = (0, 0, SOCKET_Z)
    socket.parent = obj
    return obj


def head_wolf(mats):
    """The head origin (0,0,0) is the centre of the collar socket."""
    b = Builder("Head_Wolf", mats)
    fur, dark = srgb("#7c8aa6"), srgb("#3b4562")
    light, cream = srgb("#aebbd0"), srgb("#efe8da")
    tooth, black = srgb("#fffaf0"), srgb("#171725")
    b.add(*lathe([(NECK_RADIUS, -.02), (NECK_RADIUS, .04), (.16, .14)], 16), PAINTED, dark)
    upright = Matrix.Translation((0, .015, -.055)) @ Matrix.Scale(1.14, 4)
    # Head tilted back: the game camera looks from above and has to see the eyes.
    tilted = upright @ Matrix.Translation((0, 0, .15)) @ Matrix.Rotation(math.radians(-13), 4, "X") \
        @ Matrix.Translation((0, 0, -.15))
    b.transform = tilted

    # Skull and muzzle. Colours are assigned to cage faces, so borders stay smooth.
    seg = 18
    rings = [(.235, .29, .09, .08, .08), (.20, .29, .175, .15, .14), (.10, .295, .245, .21, .20),
             (0, .295, .268, .225, .21), (-.09, .285, .250, .205, .19), (-.155, .270, .195, .150, .125),
             (-.205, .258, .142, .096, .075), (-.27, .250, .116, .074, .062), (-.335, .246, .102, .064, .058),
             (-.370, .244, .072, .042, .042)]
    coat = []
    for i in range(len(rings) - 1):
        for s in range(seg):
            if i == 0 or (s == 4 and i < 7):
                coat.append(dark)
            elif (i >= 5 and s in (0, 8)) or (i >= 4 and 9 <= s):
                coat.append(cream)
            else:
                coat.append(light if 9 <= s else fur)
    b.add(*loft(rings, seg, 2.3), PAINTED, coat + [dark, cream], subdiv=1, sharp=70)
    # Lower jaw, mouth interior and fangs.
    b.add(*loft([(-.10, .150, .14, .05, .05), (-.19, .142, .110, .035, .045), (-.27, .140, .084, .026, .038),
                 (-.322, .143, .056, .018, .026)], 12), PAINTED, cream, subdiv=1, sharp=70)
    b.add(*loft([(-.10, .175, .12, .03, .03), (-.21, .175, .092, .03, .03), (-.31, .175, .064, .025, .022)], 10),
          PAINTED, srgb("#5a1626"))
    for x, y, ln in ((.062, -.330, .066), (.090, -.262, .036)):
        b.add(*tuft((x, y, .208), (x * .96, y - .006, .208 - ln), .016, .016, (0, -1, 0)), PAINTED, tooth,
              sharp=75, mirror=True)
    b.add(*tuft((.045, -.305, .155), (.047, -.315, .205), .012, .012, (0, -1, 0)), PAINTED, tooth, sharp=75, mirror=True)
    b.add(*ball((0, -.372, .286), (.056, .036, .038), 12, 6), PAINTED, black, sharp=80)

    # Eyes under heavy brows.
    eye = frame((.121, -.196, .318), (.62, -.78, .22), (0, 0, 1)) @ Matrix.Rotation(math.radians(20), 4, "Z")
    for at, size, tone in (((0, 0, .004), (.066, .048, .016), black), ((0, 0, .010), (.054, .038, .017), srgb("#ffbe1f")),
                           ((-.006, -.002, .022), (.015, .026, .009), black), ((.012, .012, .026), (.008, .008, .006), WHITE)):
        v, f = ball(at, size, 12, 6)
        b.add([eye @ Vector(p) for p in v], f, PAINTED, tone, sharp=80, mirror=True)
    b.add(*tuft((.030, -.258, .334), (.245, -.105, .458), .035, .030, (.3, -1, .5), .022), PAINTED, dark,
          sharp=75, mirror=True)

    # Ears.
    b.add(*tuft((.150, .03, .40), (.262, .045, .735), .118, .050, (.25, -1, 0), -.02), PAINTED,
          lambda c: mix(fur, dark, (c.z - .48) / .16), sharp=75, mirror=True)
    b.add(*tuft((.155, -.012, .43), (.248, .006, .675), .072, .026, (.25, -1, 0), -.014), PAINTED,
          srgb("#c9737f"), sharp=75, mirror=True)

    # Fur: cheeks, a ruff covering the collar, and a mane.
    for root, tip, wd, col in (
            ((.18, .00, .33), (.395, .10, .345), .085, fur), ((.19, -.03, .25), (.405, .06, .195), .090, light),
            ((.16, -.06, .18), (.330, .00, .060), .085, cream)):
        b.add(*tuft(root, tip, wd, .050, (.45, -1, .1), .018), PAINTED, col, sharp=75, mirror=True)
    b.transform = upright
    for layer, (count, r0, r1, z0, z1, wd) in enumerate(((10, .10, .275, .17, .020, .098), (9, .09, .235, .22, .085, .095))):
        for i in range(count):
            a = 2 * math.pi * (i + layer * .5) / count
            front = math.cos(a) > .55
            tone = cream if front else (light if layer == 0 else fur)
            b.add(*tuft(polar(r0, a, z0), polar(r1, a, z1), wd, .045, polar(1, a, .6), .045), PAINTED, tone, sharp=75)
    b.transform = tilted
    for y, z, ty, tz, wd in ((.02, .47, .230, .600, .085), (.09, .43, .345, .500, .095), (.13, .36, .385, .370, .100),
                             (.13, .27, .355, .225, .095)):
        b.add(*tuft((0, y, z), (0, ty, tz), .075, wd * .7, (1, 0, 0)), PAINTED, dark, sharp=75)
        b.add(*tuft((.07, y, z - .03), (.13, ty - .03, tz - .045), .055, wd * .5, (1, 0, 0)), PAINTED,
              mix(fur, dark, .5), sharp=75, mirror=True)
    return b.finish()


HEADS = {"Wolf": head_wolf}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return make_materials()


def save(obj, folder, name):
    for root in (SOURCES, EXPORTS):
        (root / folder).mkdir(parents=True, exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(o == obj or o.parent == obj)
    bpy.ops.export_scene.gltf(filepath=str(EXPORTS / folder / f"{name}.glb"), use_selection=True, export_yup=True,
                              export_vertex_color="MATERIAL", export_apply=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCES / folder / f"{name}.blend"), compress=True)
    obj.data.calc_loop_triangles()
    print(f"{name}: {len(obj.data.loop_triangles)} triangles, size {tuple(round(d, 3) for d in obj.dimensions)}")


if __name__ == "__main__":
    save(build_base(reset()), Path("Pawns") / SET_NAME, f"base_{SET_NAME.lower()}")
    for key, builder in HEADS.items():
        save(builder(reset()), Path("Pawns") / SET_NAME, f"head_{key.lower()}")
