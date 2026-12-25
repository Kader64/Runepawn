"""Protective rune on a tile, all in the owner's colour. The origin is on the tile surface, a pawn can stand on it."""
import math

from mathutils import Matrix

from meshkit import PLAYER, WHITE, Builder, lathe, strokes


# A shield, which is what the rune gives.
CORNERS = ((-.95, .80), (0, 1), (.95, .80), (.85, -.10), (0, -1), (-.85, -.10))
SHIELD = tuple(zip(CORNERS, CORNERS[1:] + CORNERS[:1])) + (((0, .50), (0, -.45)), ((-.42, .15), (.42, .15)))
# Invented signs between the two rings of the circle, in turns.
SIGNS = (
    (((-1, -.7), (0, .8)), ((0, .8), (1, -.7))),
    (((-1, 0), (0, 1)), ((0, 1), (1, 0)), ((1, 0), (0, -1)), ((0, -1), (-1, 0))),
)


def ring(inner, outer):
    """Flat band on the tile with bevelled edges."""
    return lathe([(outer, 0), (outer, .012), (outer - .008, .018), (inner + .008, .018), (inner, .012), (inner, 0)], 48)


def circle(b):
    """Two rings with signs between them, the same for every rune."""
    for inner, outer in ((.432, .478), (.312, .342)):
        verts, faces = ring(inner, outer)
        b.add(verts, faces[:-2], PLAYER, WHITE, sharp=40)  # without the caps, so the tile is seen through the ring
    for k in range(8):
        a = 2 * math.pi * k / 8
        place = Matrix.Translation((.390 * math.sin(a), .390 * math.cos(a), .003)) @ Matrix.Rotation(-a, 4, "Z")
        b.add(*strokes(SIGNS[k % 2], .032, .0125, .012), PLAYER, WHITE, matrix=place, sharp=30)


def build_rune(mats):
    b = Builder("Rune", mats)
    circle(b)
    b.add(*strokes(SHIELD, .245, .040, .024), PLAYER, WHITE, matrix=Matrix.Translation((0, 0, .003)), sharp=30)
    return b.finish(ao_distance=.12)
