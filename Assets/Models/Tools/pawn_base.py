"""Shared pawn base: a foot that never changes and the clothes of the Runestone set."""
import math

import bpy
from mathutils import Matrix

from meshkit import METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, lathe, mix, polar, srgb, tube

SOCKET_Z = 0.64  # height of the head mounting point above the tile

GOLD = srgb("#f2b63c")
STONE = srgb("#8d93a8")
STONE_DARK = srgb("#3a3f57")
LEATHER = srgb("#94623c")


def foot(b):
    """Smooth stone and a plain gold ring. The same for every pawn in every set."""
    b.add(*lathe([(.425, 0), (.445, .02), (.445, .075), (.415, .115), (.36, .13), (.02, .13)], 40), PAINTED,
          lambda c: mix(mix(STONE, STONE_DARK, .45), STONE, c.z / .09))
    b.add(*lathe([(.30, .12), (.345, .13), (.35, .145), (.345, .160), (.31, .172), (.1, .172)], 40), METAL, GOLD)


def runestone_robe(b):
    """Clothes of the Runestone set, from the ring up to the collar. A new set brings its own."""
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


def build_base(mats):
    b = Builder("PawnBase", mats)
    foot(b)
    runestone_robe(b)
    obj = b.finish()
    socket = bpy.data.objects.new("HeadSocket", None)
    bpy.context.collection.objects.link(socket)
    socket.empty_display_size = .1
    socket.location = (0, 0, SOCKET_Z)
    socket.parent = obj
    return obj
