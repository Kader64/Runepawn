"""Open bear trap. The origin is on the tile surface, the trap fits one tile and a pawn can stand in it."""
import math

from mathutils import Matrix, Vector

from meshkit import METAL, PAINTED, PLAYER, WHITE, Builder, lathe, srgb, tube, tuft


def build_trap(mats):
    b = Builder("Trap", mats)
    iron, edge = srgb("#4a5168"), srgb("#eef2f8")
    # Two open jaws with large teeth leaning outwards.
    for side in (0, math.pi):
        turn = Matrix.Rotation(side, 4, "Z")
        arc = [(.385 * math.sin(a), -.385 * math.cos(a), .050) for a in (math.radians(-82 + 164 * k / 14) for k in range(15))]
        b.add(*tube(arc, .042, 6), PAINTED, iron, matrix=turn, sharp=80)
        for k in range(5):
            a = math.radians(-62 + 31 * k)
            out = Vector((math.sin(a), -math.cos(a), 0))
            b.add(*tuft(out * .385 + Vector((0, 0, .06)), out * .430 + Vector((0, 0, .270)), .066, .040, out), METAL, edge,
                  matrix=turn, sharp=50)
        # Spring on the side where the jaws meet.
        b.add(*lathe([(.088, 0), (.088, .060), (.060, .085), (.01, .085)], 12), PAINTED, iron,
              matrix=turn @ Matrix.Translation((.385, 0, 0)), sharp=40)
    # Crossbar and the pressure plate in the owner's colour.
    b.add(*tube([(-.385, 0, .022), (.385, 0, .022)], .030, 6), PAINTED, iron, sharp=80)
    b.add(*lathe([(.215, 0), (.215, .045), (.190, .062), (.01, .062)], 20), PAINTED, iron, sharp=40)
    b.add(*lathe([(.170, .05), (.170, .072), (.150, .082), (.01, .082)], 20), PLAYER, WHITE, sharp=40)
    return b.finish(ao_distance=.12)
