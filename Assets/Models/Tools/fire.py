"""Burning tile that Inferno leaves behind: a flat sign of a flame in a ring of the owner's colour. The origin is on the tile surface, a pawn can stand on it."""
import math

from meshkit import PAINTED, PLAYER, WHITE, Builder, lathe, srgb
from rune import ring

# Outlines on a field of 100 x 100 with y down: curves as (start, control, control, end), arcs of the round bottom as (centre, radii).
OUTER = (((54, 5), (58, 24), (84, 38), (84, 64)), ((50, 64), (34, 31)), ((16, 64), (16, 50), (24, 44), (28, 32)),
         ((28, 32), (34, 36), (36, 40), (37, 46)), ((37, 46), (46, 36), (52, 22), (54, 5)))
INNER = (((53, 44), (56, 54), (68, 60), (68, 72)), ((50, 72), (18, 16)), ((32, 72), (32, 62), (38, 60), (41, 54)),
         ((41, 54), (44, 58), (45, 60), (46, 62)), ((46, 62), (50, 56), (52, 50), (53, 44)))


def outline(parts, size, steps=7):
    points = []
    for part in parts:
        for k in range(steps):
            t = k / steps
            if len(part) == 2:
                (x, y), (rx, ry) = part
                points.append((x + rx * math.cos(math.pi * t), y + ry * math.sin(math.pi * t)))
            else:
                weights = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
                points.append(tuple(sum(w * p[axis] for w, p in zip(weights, part)) for axis in (0, 1)))
    return [((x - 50) / 100 * size, (50 - y) / 100 * size) for x, y in points]


def plate(points, bottom, top):
    """Flat shape between two heights, without the hidden underside."""
    count = len(points)
    verts = [(x, y, z) for z in (bottom, top) for x, y in points]
    turn = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1]))
    order = range(count) if turn > 0 else range(count - 1, -1, -1)
    loop = list(order)
    return verts, [tuple(count + i for i in loop)] + [(a, b, count + b, count + a) for a, b in zip(loop, loop[1:] + loop[:1])]


def build_fire(mats):
    b = Builder("Fire", mats)
    verts, faces = ring(.425, .480)
    b.add(verts, faces[:-2], PLAYER, WHITE, sharp=40)
    b.add(*lathe([(.415, 0), (.408, .008), (.01, .008)], 40), PAINTED, srgb("#4a2030"), sharp=40)
    b.add(*plate(outline(OUTER, .74), .008, .022), PAINTED, srgb("#ff7a1a"), sharp=30)
    b.add(*plate(outline(INNER, .74), .022, .030), PAINTED, srgb("#ffe27a"), sharp=30)
    return b.finish(ao_distance=.02)
