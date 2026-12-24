"""Protective rune on a tile. The origin is on the tile surface, the stone is flat enough for a pawn to stand on it."""
import math

from mathutils import Matrix

from meshkit import PAINTED, PLAYER, RUNE, WHITE, Builder, lathe, mix, srgb, strokes


# A shield, which is what the rune gives.
CORNERS = ((-.95, .80), (0, 1), (.95, .80), (.85, -.10), (0, -1), (-.85, -.10))
SIGN = tuple(zip(CORNERS, CORNERS[1:] + CORNERS[:1])) + (((0, .50), (0, -.45)), ((-.42, .15), (.42, .15)))


def build_rune(mats):
    b = Builder("Rune", mats)
    stone, dark = srgb("#8d93a8"), srgb("#3a3f57")
    b.add(*lathe([(.455, 0), (.455, .024), (.425, .040), (.01, .040)], 8), PAINTED, lambda p: mix(dark, stone, p.z / .03), sharp=30)
    # Ring in the owner's colour, as on the plate of a trap.
    b.add(*lathe([(.405, .036), (.400, .054), (.330, .054), (.325, .036)], 40), PLAYER, WHITE, sharp=40)
    b.add(*strokes(SIGN, .225, .030, .014), RUNE, WHITE, matrix=Matrix.Translation((0, 0, .044)), sharp=30)
    for k in range(8):
        a = 2 * math.pi * (k + .5) / 8
        b.add(*lathe([(.022, 0), (.022, .008), (.010, .014)], 6), RUNE, WHITE, matrix=Matrix.Translation((.366 * math.sin(a), .366 * math.cos(a), .052)), sharp=30)
    return b.finish(ao_distance=.12)
