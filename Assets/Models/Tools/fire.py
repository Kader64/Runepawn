"""Fire rune that Inferno leaves behind: a flame in the circle of the runes, all in the owner's colour. The origin is on the tile surface, a pawn can stand on it."""
import math

from mathutils import Matrix, Vector

from meshkit import PLAYER, WHITE, Builder
from rune import circle

# Outlines on a field of 100 x 100 with y down: curves as (start, control, control, end), arcs of the round bottom as (centre, radii).
OUTER = (((54, 5), (58, 24), (84, 38), (84, 64)), ((50, 64), (34, 31)), ((16, 64), (16, 50), (24, 44), (28, 32)),
         ((28, 32), (34, 36), (36, 40), (37, 46)), ((37, 46), (46, 36), (52, 22), (54, 5)))
INNER = (((53, 44), (56, 54), (68, 60), (68, 72)), ((50, 72), (18, 16)), ((32, 72), (32, 62), (38, 60), (41, 54)),
         ((41, 54), (44, 58), (45, 60), (46, 62)), ((46, 62), (50, 56), (52, 50), (53, 44)))

# Of the circle of the runes, so that some of the tile is seen around the fire.
SCALE = .86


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


def frame_of(points, width, bottom, top):
    """Line of the given width along the inside of a closed outline."""
    count = len(points)
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1]))
    if area < 0:
        points = points[::-1]
    inside = []
    for i, p in enumerate(points):
        before, after = Vector(points[i - 1]), Vector(points[(i + 1) % count])
        here = Vector(p)
        one, two = (here - before).normalized(), (after - here).normalized()
        normals = Vector((-one.y, one.x)), Vector((-two.y, two.x))
        middle = (normals[0] + normals[1]).normalized()
        inside.append(here + middle * min(width / max(.3, middle.dot(normals[0])), width * 2))
    verts = [(x, y, z) for z in (bottom, top) for ring_points in (points, inside) for x, y in ring_points]
    faces = []
    for i in range(count):
        j = (i + 1) % count
        o, n = 2 * count, count
        faces += [(o + i, o + j, o + n + j, o + n + i), (i, j, o + j, o + i), (n + j, n + i, o + n + i, o + n + j)]
    return verts, faces


def build_fire(mats):
    b = Builder("Fire", mats)
    circle(b)
    outer, inner = outline(OUTER, .56), outline(INNER, .56)
    b.add(*frame_of(outer, .030, .003, .024), PLAYER, WHITE, sharp=30)
    b.add(*plate(inner, .003, .024), PLAYER, WHITE, sharp=30)
    fire = b.finish(ao_distance=.12)
    fire.data.transform(Matrix.Diagonal((SCALE, SCALE, 1, 1)))
    return fire
