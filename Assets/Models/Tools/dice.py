"""Six-sided die. The origin is its centre, the side is 1."""
import math

from mathutils import Matrix, Vector

from meshkit import METAL, PAINTED, RUNE, WHITE, Builder, frame, lathe, mix, srgb, tube

# Value -> outward direction in Blender. Opposite sides add up to 7.
FACES = {1: (0, 0, 1), 6: (0, 0, -1), 2: (0, -1, 0), 5: (0, 1, 0), 3: (1, 0, 0), 4: (-1, 0, 0)}
D = .24
PIPS = {1: [(0, 0)], 2: [(-D, D), (D, -D)], 3: [(-D, D), (0, 0), (D, -D)], 4: [(-D, D), (D, D), (-D, -D), (D, -D)],
        5: [(-D, D), (D, D), (0, 0), (-D, -D), (D, -D)], 6: [(-D, D), (D, D), (-D, 0), (D, 0), (-D, -D), (D, -D)]}


def build_dice(mats):
    b = Builder("Dice", mats)
    b.transform = Matrix.Scale(.95, 4)  # brings the size including pips down to 1
    ivory, stone = srgb("#f4ecd8"), srgb("#39405e")
    h = .47
    cube = [(x, y, z) for x in (-h, h) for y in (-h, h) for z in (-h, h)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    b.add(cube, faces, PAINTED, stone, bevel=.07, sharp=30)
    for value, normal in FACES.items():
        up = (0, 1, 0) if abs(normal[2]) else (0, 0, 1)
        m = frame(Vector(normal) * h, normal, up)
        plate = []
        for z, s in ((-.02, .395), (.018, .395), (.030, .380)):
            for k in range(20):
                a = 2 * math.pi * (k + .5) / 20
                c, n = math.cos(a), math.sin(a)
                plate.append((math.copysign(abs(c) ** .45, c) * s, math.copysign(abs(n) ** .45, n) * s, z))
        quads = [(r * 20 + k, r * 20 + (k + 1) % 20, r * 20 + 20 + (k + 1) % 20, r * 20 + 20 + k)
                 for r in range(2) for k in range(20)]
        b.add(plate, quads + [tuple(range(40, 60))], PAINTED, ivory, matrix=m, sharp=50)
        b.add(*tube([(x, y, .012) for x, y, _ in plate[:20]], .017, 5, closed=True), METAL, srgb("#f2b63c"), matrix=m, sharp=80)
        big = 1.5 if value == 1 else 1
        for x, y in PIPS[value]:
            at = m @ Matrix.Translation((x, y, .030))
            b.add(*lathe([(.082 * big, -.01), (.082 * big, .008), (.066 * big, .010)], 14), PAINTED, stone, matrix=at)
            b.add(*lathe([(.058 * big, 0), (.058 * big, .014), (.030 * big, .026)], 10), RUNE, WHITE, matrix=at, sharp=60)
    return b.finish(ao_distance=.12)
