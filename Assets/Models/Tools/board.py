"""The board without its sides, on a 13 x 13 grid. The top of the tiles is z = 0, the origin is the centre.

The four sides are separate models from sides.py. The nodes Track_00..47 mark the track, clockwise from the bottom left arm.
"""
import math
import random

import bpy
from mathutils import Matrix, Vector

from meshkit import METAL, PAINTED, Builder, lathe, mix, screen

GOLD, SAND, SAND2 = screen("#ffc850"), screen("#f3e6c8"), screen("#e6d3ab")
STONE, STONE_LIGHT, NIGHT, CRYSTAL = screen("#8a80ad"), screen("#a89ec9"), screen("#30245a"), screen("#c3a0ff")


REACH = 6  # from the middle tile to the outermost one: 6 gives a track of 48 tiles, 7 gives 56
TILES_PER_SIDE = 4 * (REACH - 1) // 2 + 2


def track_cells():
    """Grid cells (column, row from the top) of the track, clockwise."""
    quarter = [(REACH - 1, r) for r in range(2 * REACH - 1, REACH, -1)] + [(c, REACH + 1) for c in range(REACH - 2, -1, -1)] \
        + [(0, REACH), (0, REACH - 1)]
    cells = []
    for q in range(4):
        for c, r in quarter:
            for _ in range(q):
                c, r = 2 * REACH - r, c  # quarter turn clockwise
            cells.append((c, r))
    return cells


def place(cell):
    return Vector((cell[0] - REACH, REACH - cell[1], 0))


def block(x0, y0, x1, y1, z0, z1):
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    return v, [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0)]


def tile(b, at, color, size=.47):
    v, f = block(at.x - size, at.y - size, at.x + size, at.y + size, -.16, 0)
    b.add(v, f, PAINTED, color, bevel=.045, sharp=30)


def crystal(b, x, y, z, h, r, lean=(0, 0)):
    m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(lean[0], 4, "X") @ Matrix.Rotation(lean[1], 4, "Y")
    b.add(*lathe([(r * .7, 0), (r, h * .55), (.01, h)], 6), PAINTED, lambda c: mix(mix(CRYSTAL, NIGHT, .25), CRYSTAL, c.z / h * 1.6), matrix=m, sharp=10)


def build_board(mats):
    b = Builder("Board", mats)
    rng = random.Random(11)

    # Slab with a stone rim and golden corners.
    v, f = block(-REACH - .75, -REACH - .75, REACH + .75, REACH + .75, -.62, -.10)
    b.add(v, f, PAINTED, NIGHT, bevel=.12, sharp=30)
    for side in range(4):
        turn = Matrix.Rotation(side * math.pi / 2, 4, "Z")
        count = round((2 * REACH + 1) / 1.5)
        width = (2 * REACH + 1) / count
        for i in range(count):
            x = width * (i + .5) - REACH - .5
            d = rng.uniform(-.015, .02)
            v, f = block(x - width / 2 + .03, -REACH - 1.08, x + width / 2 - .03, -REACH - .56, -.5, .06 + d)
            b.add(v, f, PAINTED, mix(STONE, STONE_LIGHT, rng.random()), bevel=.06, sharp=30, matrix=turn)
        v, f = block(-REACH - 1.2, -REACH - 1.2, -REACH - .48, -REACH - .48, -.56, .16)
        b.add(v, f, METAL, GOLD, bevel=.09, sharp=30, matrix=turn)
        crystal(b, *(turn @ Vector((-REACH - .84, -REACH - .84, 0))).xy, .14, .42, .17)

    # Track. The start tiles belong to the sides.
    nodes = {}
    for i, cell in enumerate(track_cells()):
        nodes[f"Track_{i:02d}"] = at = place(cell)
        if i % TILES_PER_SIDE:
            tile(b, at, SAND if sum(cell) % 2 else SAND2)

    # Crystal in the middle.
    tile(b, Vector((0, 0, 0)), STONE)
    b.add(*lathe([(.40, -.02), (.40, .05), (.31, .10), (.05, .10)], 8), METAL, GOLD, sharp=20)
    crystal(b, 0, 0, .08, 1.0, .22)
    for k in range(5):
        a = 2 * math.pi * k / 5 + .3
        crystal(b, .17 * math.cos(a), .17 * math.sin(a), .08, .46, .09, (-.35 * math.sin(a), .35 * math.cos(a)))

    obj = b.finish(ao_distance=.45, ao_strength=.5)
    add_nodes(obj, nodes)
    return obj


def add_nodes(obj, nodes, scale=1):
    for name, at in nodes.items():
        e = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(e)
        e.empty_display_size, e.location, e.parent, e.scale = .2, at, obj, (scale,) * 3
