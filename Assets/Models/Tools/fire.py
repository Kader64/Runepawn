"""Burning tile that Inferno leaves behind, with a ring in the owner's colour. The origin is on the tile surface, a pawn can stand in it."""
import math

from mathutils import Vector

from meshkit import PAINTED, PLAYER, WHITE, Builder, lathe, mix, polar, srgb, tuft
from rune import ring


def build_fire(mats):
    b = Builder("Fire", mats)
    coal, red, orange, yellow, hot = srgb("#3a2436"), srgb("#d8301c"), srgb("#ff7a1a"), srgb("#ffc22e"), srgb("#fff0a0")
    verts, faces = ring(.415, .480)
    b.add(verts, faces[:-2], PLAYER, WHITE, sharp=40)
    b.add(*lathe([(.385, 0), (.360, .020), (.01, .030)], 20), PAINTED, coal, sharp=40)
    # The same flames as in the crown of Inferno: dark red outside, hot yellow inside.
    for count, r0, r1, top, width, tone, off in ((9, .325, .375, .36, .115, red, 0), (7, .205, .200, .58, .125, orange, .5), (4, .085, .050, .74, .110, yellow, .2)):
        for i in range(count):
            a = 2 * math.pi * (i + off) / count
            root, tip = Vector(polar(r0, a, .01)), Vector(polar(r1, a + .35, top + .06 * math.sin(i * 2.4)))
            b.add(*tuft(root, tip, width, .060, polar(1, a, 0), .05), PAINTED,
                  lambda p, tone=tone: mix(yellow if tone != yellow else hot, tone, p.z / .20), sharp=75)
    return b.finish(ao_distance=.05)
