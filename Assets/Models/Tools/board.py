"""Classic cross board on a 15 x 15 grid. The top of the tiles is z = 0, the origin is the centre.

Nodes mark positions: Track_00..55, HomeLane_<seat>_0..4, StartBase_<seat>_0..3, Home_<seat>_0..3.
Seat 0 plays from the bottom of the screen (-Y in Blender, +Z in Godot). The board for four has seats 1 to 3 clockwise from it.
"""
import math
import random

import bpy
from mathutils import Matrix, Vector

from meshkit import METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, glyph, lathe, mix, polar, srgb, tube, tuft

BOARD_MATERIALS = ("Painted", "Metal", "PlayerColor_0", "Rune", "PlayerColor_1", "PlayerRune_0", "PlayerRune_1")
BOARD_FOUR_MATERIALS = BOARD_MATERIALS + ("PlayerColor_2", "PlayerColor_3", "PlayerRune_2", "PlayerRune_3")
PLAYERS, PLAYER_RUNES = (PLAYER, 4, 7, 8), (5, 6, 9, 10)  # material indices for each seat
HOME_HEIGHT, HOME_SCALE = .10, .5  # finished pawns stand on a podium at half size
GOLD, SAND, SAND2 = srgb("#f2b63c"), srgb("#ecd9a8"), srgb("#d8bd84")
STONE, STONE_DARK, GRASS, GRASS2 = srgb("#8d93a8"), srgb("#343a56"), srgb("#6fae3d"), srgb("#4a8a3a")


TRAY, TRAY_RADIUS = Vector((-3.6, -3.6, 0)), 1.4  # flat spot for the die roll, in quarter 0 coordinates
BASE_RADIUS, BASE_LAWN = 2.72, 2.90  # start base circle and half the side of the lawn around it
INNER_TRAY_RADIUS = 1.06  # the same spot inside a start base, on the board without groves
TREES = ((-6.4, -6.3, 1.25), (-5.1, -6.7, .95), (-6.8, -4.8, 1.0), (-2.5, -6.6, .85), (-6.6, -2.5, .9), (-5.6, -5.4, .7))


def scatter(rng, margin):
    """Random point in a grove, away from the die tray and the trees."""
    while True:
        p = Vector((rng.uniform(-7.1, -1.9), rng.uniform(-7.1, -1.9), 0))
        if (p - TRAY).length > TRAY_RADIUS + .35 + margin and \
                all((p - Vector((x, y, 0))).length > .45 * s + margin for x, y, s in TREES):
            return p


def die_tray(b, m):
    """Stone circle with a flat floor at z = 0."""
    b.add(*lathe([(TRAY_RADIUS + .06, -.08), (TRAY_RADIUS + .06, 0), (.02, 0)], 40), PAINTED, srgb("#4a5478"), matrix=m)
    b.add(*tube([(math.cos(a) * (TRAY_RADIUS + .03), math.sin(a) * (TRAY_RADIUS + .03), .01)
                 for a in (2 * math.pi * k / 40 for k in range(40))], .035, 5, closed=True), METAL, GOLD, matrix=m, sharp=80)
    for k in range(12):
        mid, half, verts = 2 * math.pi * k / 12, math.pi / 12 - .02, []
        for i in range(3):
            a = mid - half + half * i
            verts += [polar(r, a, z) for r, z in ((TRAY_RADIUS + .05, -.08), (TRAY_RADIUS + .32, -.08),
                                                  (TRAY_RADIUS + .32, .07), (TRAY_RADIUS + .05, .07))]
        faces = [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(2) for j in range(4)]
        b.add(verts, faces + [(0, 1, 2, 3), (8, 9, 10, 11)], PAINTED, mix(STONE, srgb("#a9a4b4"), k % 3 / 2),
              bevel=.03, sharp=30, matrix=m)


def track_cells():
    """Grid cells (column, row from the top) of tiles 0..55, clockwise."""
    quarter = [(6, r) for r in range(13, 7, -1)] + [(c, 8) for c in range(5, -1, -1)] + [(0, 7), (0, 6)]
    cells = []
    for q in range(4):
        for c, r in quarter:
            for _ in range(q):
                c, r = 14 - r, c  # quarter turn clockwise
            cells.append((c, r))
    return cells


def place(cell):
    return Vector((cell[0] - 7, 7 - cell[1], 0))


def block(x0, y0, x1, y1, z0, z1):
    v = [(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
    return v, [(4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0)]


def tile(b, at, mat, color, size=.47):
    v, f = block(at.x - size, at.y - size, at.x + size, at.y + size, -.16, 0)
    b.add(v, f, mat, color, bevel=.045, sharp=30)


def sign(b, at, index, size, mat, turn=0):
    m = Matrix.Translation(at) @ Matrix.Rotation(turn, 4, "Z")
    b.add(*glyph(index, size, size * .19, .004), mat, WHITE, matrix=m)


def start_rune(b, at, mat):
    """Round sign of a beginning: a four-pointed guiding star in a ring."""
    m = Matrix.Translation(at)
    seg = 40
    ring = [(r * math.sin(a), r * math.cos(a), z) for r, z in ((.385, -.01), (.385, .006), (.325, .006), (.325, -.01))
            for a in (2 * math.pi * k / seg for k in range(seg))]
    b.add(ring, [(r * seg + k, r * seg + (k + 1) % seg, r * seg + seg + (k + 1) % seg, r * seg + seg + k)
                 for r in range(3) for k in range(seg)], mat, WHITE, matrix=m, sharp=30)
    star = []
    for k in range(8):
        a, r = math.pi * k / 4, .275 if k % 2 == 0 else .085
        star.append((r * math.sin(a), r * math.cos(a), .004))
    b.add(star + [(0, 0, .022)], [(k, (k + 1) % 8, 8) for k in range(8)], mat, WHITE, matrix=m, sharp=5)
    for k in range(4):
        a = math.pi * (k + .5) / 2
        b.add(*lathe([(.034, -.01), (.034, .006), (.004, .008)], 12), mat, WHITE,
              matrix=m @ Matrix.Translation((.215 * math.sin(a), .215 * math.cos(a), 0)))


def stone(b, rng, at, s):
    b.add(*lathe([(s, 0), (s * .95, s * .5), (s * .5, s * .85), (.02, s * .9)], 7,
                 lambda a, i: (1 + .12 * math.sin(2 * a + 1), 0)), PAINTED,
          mix(STONE, srgb("#b3aebb"), rng.random()), matrix=Matrix.Translation(at), sharp=25)


def grass(b, rng, at):
    for _ in range(3):
        a = rng.uniform(0, 6.28)
        tip = at + Vector((.10 * math.cos(a), .10 * math.sin(a), rng.uniform(.14, .24)))
        b.add(*tuft(at, tip, .035, .012, (math.sin(a), 1, 0)), PAINTED, GRASS2, sharp=75)


def tree(b, x, y, s, tone):
    m = Matrix.Translation((x, y, -.06)) @ Matrix.Scale(s, 4)
    b.add(*lathe([(.13, 0), (.09, .15), (.08, .45)], 8), PAINTED, srgb("#7a4c2c"), matrix=m)
    for r, z, h in ((.52, .32, .55), (.41, .66, .50), (.28, 1.0, .48)):
        b.add(*lathe([(r * .6, z + .03), (r, z), (r * .55, z + h * .5), (.02, z + h)], 9,
                     lambda a, i: (1 + .08 * math.cos(3 * a), 0)), PAINTED,
              lambda p, z=z, h=h: mix(mix(tone, STONE_DARK, .25), tone, (p.z - z) / h * 1.6), matrix=m, sharp=50)


def crystal(b, x, y, z, h, r, lean=(0, 0)):
    m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(lean[0], 4, "X") @ Matrix.Rotation(lean[1], 4, "Y")
    b.add(*lathe([(r * .7, 0), (r, h * .55), (.01, h)], 6), RUNE, WHITE, matrix=m, sharp=10)


def start_base(b, seat, m, die_inside):
    """Circle in the player's colour with four pedestals. Returns their places."""
    b.add(*lathe([(BASE_RADIUS, -.08), (BASE_RADIUS, .0), (2.60, .03), (2.40, .03), (2.36, -.03), (.02, -.03)], 40),
          METAL, GOLD, matrix=m, sharp=40)
    b.add(*lathe([(2.36, -.06), (2.36, -.012), (.02, -.012)], 40), PLAYERS[seat], (.30,) * 3, matrix=m)
    signs, ring, offset, size = (8, 1.98, .85, 1) if not die_inside else (4, 1.72, 1.24, .9)
    for k in range(signs):
        a = 2 * math.pi * (k + (0 if die_inside else .5)) / signs
        sign(b, m @ Vector((ring * math.sin(a), ring * math.cos(a), -.010)), k if signs == 8 else (2 * k + seat) % 8, .19 if signs == 8 else .24,
             PLAYER_RUNES[seat], -a)
    if die_inside:
        # Flat stone floor at z = 0 for the die roll.
        b.add(*lathe([(INNER_TRAY_RADIUS, -.05), (INNER_TRAY_RADIUS, 0), (.02, 0)], 40), PAINTED, srgb("#4a5478"), matrix=m)
        b.add(*tube([(math.cos(a) * INNER_TRAY_RADIUS, math.sin(a) * INNER_TRAY_RADIUS, .005)
                     for a in (2 * math.pi * k / 40 for k in range(40))], .035, 5, closed=True), METAL, GOLD, matrix=m, sharp=80)
    places = []
    for x, y in ((-offset, -offset), (offset, -offset), (-offset, offset), (offset, offset)):
        at = m @ Vector((x, y, 0))
        places.append(Vector((at.x, at.y, .06)))
        p = Matrix.Translation(at) @ Matrix.Diagonal((size, size, 1, 1))
        b.add(*lathe([(.62, -.05), (.62, .02), (.56, .06), (.01, .06)], 24), PAINTED, STONE, matrix=p, sharp=40)
        b.add(*tube([(.575 * math.cos(t), .575 * math.sin(t), .045) for t in (2 * math.pi * j / 24 for j in range(24))],
                    .028, 5, closed=True), METAL, GOLD, matrix=p, sharp=80)
    return places


def lawn(b, rng, m):
    """Stones in the four corners around a start base and tufts of grass at random all around it."""
    taken = []
    for k in range(4):
        corner = Matrix.Rotation(k * math.pi / 2, 4, "Z")
        for x, y, s in ((2.45, 2.45, .25), (2.10, 2.60, .13), (2.64, 2.12, .10)):
            at = corner @ Vector((x + rng.uniform(-.05, .05), y + rng.uniform(-.05, .05), -.05))
            s *= rng.uniform(.9, 1.1)
            taken.append((at, s + .10))
            stone(b, rng, m @ at, s)
    tufts = 0
    while tufts < 20:
        a = rng.uniform(0, 2 * math.pi)
        # The lawn is square, so it is narrow at the sides and deep in the corners.
        edge = BASE_LAWN / max(abs(math.sin(a)), abs(math.cos(a)))
        low, high = BASE_RADIUS + .11, edge - .28  # the blades lean, so they need room to stay inside the lawn
        if high < low:
            continue
        r = rng.uniform(low, high)
        at = Vector((r * math.sin(a), r * math.cos(a), -.06))
        if all((at - o).length > d for o, d in taken):
            taken.append((at, .20))
            grass(b, rng, m @ at)
            tufts += 1


def build_board(mats, players=2):
    b = Builder("Board", mats)
    sides = {q * players // 4: q for q in range(0, 4, 4 // players)}  # quarter of the board for each seat
    seats = {q: seat for seat, q in sides.items()}
    rng = random.Random(11)
    nodes = {}

    # Slab with a stone rim and golden corners.
    v, f = block(-7.75, -7.75, 7.75, 7.75, -.62, -.10)
    b.add(v, f, PAINTED, STONE_DARK, bevel=.12, sharp=30)
    for side in range(4):
        turn = Matrix.Rotation(side * math.pi / 2, 4, "Z")
        for i in range(10):
            x = -6.75 + 1.5 * i
            d = rng.uniform(-.015, .02)
            v, f = block(x - .72, -8.08, x + .72, -7.56, -.5, .06 + d)
            b.add(v, f, PAINTED, mix(STONE, srgb("#a9a4b4"), rng.random()), bevel=.06, sharp=30, matrix=turn)
        v, f = block(-8.2, -8.2, -7.48, -7.48, -.56, .16)
        b.add(v, f, METAL, GOLD, bevel=.09, sharp=30, matrix=turn)
        crystal(b, *(turn @ Vector((-7.84, -7.84, 0))).xy, .14, .42, .17)

    # Track. Start tiles use the player colour.
    track = track_cells()
    for i, cell in enumerate(track):
        at = place(cell)
        nodes[f"Track_{i:02d}"] = at
        if i % 14 == 0 and i // 14 in seats:
            seat = seats[i // 14]
            tile(b, at, PLAYERS[seat], (.30,) * 3)
            start_rune(b, at + Vector((0, 0, .002)), PLAYER_RUNES[seat])
        else:
            tone = SAND if sum(cell) % 2 else SAND2
            tile(b, at, PAINTED, mix(tone, STONE, rng.uniform(0, .10)))

    # Home lanes: in player colours, or plain where nobody plays.
    for q in range(4):
        turn = Matrix.Rotation(-q * math.pi / 2, 4, "Z")
        seat = seats.get(q)
        for k in range(5):
            at = turn @ place((7, 13 - k))
            if seat is None:
                tile(b, at, PAINTED, mix(STONE, STONE_DARK, .25))
            else:
                nodes[f"HomeLane_{seat}_{k}"] = at
                tile(b, at, PLAYERS[seat], (.72,) * 3 if k % 2 else WHITE)

    # Home: a podium at the end of each lane for four half-size pawns. A crystal stands in the middle.
    for cell in ((0, 0), (-1, 0), (1, 0)) if players == 2 else ((0, 0),):
        tile(b, Vector((*cell, 0)), PAINTED, mix(STONE, STONE_DARK, .25))
    for seat, q in sides.items():
        turn = Matrix.Rotation(-q * math.pi / 2, 4, "Z")
        v, f = block(-.47, -1.47, .47, -.53, -.16, .05)
        b.add(v, f, METAL, GOLD, bevel=.045, sharp=30, matrix=turn)
        v, f = block(-.41, -1.41, .41, -.59, 0, HOME_HEIGHT)
        b.add(v, f, PLAYERS[seat], WHITE, bevel=.02, sharp=30, matrix=turn)
        for k, (x, y) in enumerate(((-.225, -.775), (.225, -.775), (-.225, -1.225), (.225, -1.225))):
            at = turn @ Vector((x, y, HOME_HEIGHT))
            nodes[f"Home_{seat}_{k}"] = at
            b.add(*lathe([(.185, -.01), (.185, .004), (.160, .006), (.155, -.004)], 20), METAL, GOLD,
                  matrix=Matrix.Translation(at))
    b.add(*lathe([(.40, -.02), (.40, .05), (.31, .10), (.05, .10)], 8), METAL, GOLD, sharp=20)
    crystal(b, 0, 0, .08, 1.0, .22)
    for k in range(5):
        a = 2 * math.pi * k / 5 + .3
        crystal(b, .17 * math.cos(a), .17 * math.sin(a), .08, .46, .09, (-.35 * math.sin(a), .35 * math.cos(a)))

    # Corners: start bases, and groves where nobody plays. Quarter 0 is bottom left.
    for q in range(4):
        turn = Matrix.Rotation(-q * math.pi / 2, 4, "Z")
        v, f = block(-7.44, -7.44, -1.56, -1.56, -.3, -.05)
        b.add(v, f, PAINTED, GRASS, bevel=.06, sharp=30, matrix=turn)
        if q in seats:
            seat, m = seats[q], turn @ Matrix.Translation((-4.5, -4.5, 0))
            for k, at in enumerate(start_base(b, seat, m, die_inside=players == 4)):
                nodes[f"StartBase_{seat}_{k}"] = at
            lawn(b, random.Random(5 + seat), m)
        else:
            die_tray(b, turn @ Matrix.Translation(TRAY))
            for x, y, s in TREES:
                spot = turn @ Vector((x, y, 0))
                tree(b, spot.x, spot.y, s, mix(srgb("#3f9a4c"), srgb("#2f7f6a"), rng.random()))
            for _ in range(9):
                spot = turn @ scatter(rng, .3) + Vector((0, 0, -.05))
                stone(b, rng, spot, rng.uniform(.12, .30))
            for _ in range(26):
                grass(b, rng, turn @ scatter(rng, .1) + Vector((0, 0, -.06)))
            for _ in range(5):
                spot = turn @ scatter(rng, .2) + Vector((0, 0, -.05))
                m = Matrix.Translation(spot) @ Matrix.Scale(rng.uniform(.8, 1.3), 4)
                b.add(*lathe([(.05, 0), (.04, .16)], 7), PAINTED, srgb("#f3e8d2"), matrix=m)
                b.add(*lathe([(.05, .14), (.15, .15), (.12, .22), (.02, .27)], 10), PAINTED, srgb("#c9468f"), matrix=m, sharp=60)

    obj = b.finish(ao_distance=.45, ao_strength=.65)
    for name, at in nodes.items():
        e = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(e)
        e.empty_display_size, e.location, e.parent = .2, at, obj
        if name.startswith("Home_"):
            e.scale = (HOME_SCALE,) * 3
    return obj


def build_board_four(mats):
    return build_board(mats, players=4)
