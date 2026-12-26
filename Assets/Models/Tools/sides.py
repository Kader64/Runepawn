"""Sides of the board: a corner, a start tile and the four places of home, drawn for the bottom side of the screen.

Every player colour has its own side, with a landscape and a sign, and a grove fills a side where nobody plays.
The game turns a side to its place, and turns SignBase and SignStart back so that they can be read.
The other nodes: StartBase_0..3, Home_0..3.
"""
import math
import random

from mathutils import Matrix, Vector

from board import GOLD, REACH, SAND2, STONE, STONE_LIGHT, add_nodes, block, place, tile
from meshkit import METAL, PAINTED, SIGNS, Builder, ball, lathe, mix, polar, screen, strokes, tube, tuft

MID = Vector((-4.5, -4.5, 0))  # centre of the corner
BASE_RADIUS, CENTRE_RADIUS = 2.72, .744
START = Vector((-1, 1 - REACH, 0))
HOME = [place((REACH, REACH + 1 + k)) for k in range(REACH - 1)]  # from the middle of the board, where the first pawn goes
HOME_HEIGHT = .05
GROUND = -.05  # height of the lawn, the water and so on
# The corner is drawn for a 6 x 6 one around MID and then shrunk to its place.
CORNER = Vector((-(REACH + 2) / 2, -(REACH + 2) / 2, 0))
FIT = Matrix.Translation(CORNER + Vector((0, 0, GROUND))) @ Matrix.Scale((REACH - 1) / 6, 4) @ Matrix.Translation(-MID - Vector((0, 0, GROUND)))
# Places of the pawns, which wait there at 0.7 of their size. From the centre of the corner along each axis: the same gap to the ring as to the place of the die.
PLATE_SCALE = .86 * .7
SLOT = (2.40 + CENTRE_RADIUS + .035) / 2 * (REACH - 1) / 6 / math.sqrt(2)


# Three tones of one colour: the player's colour on tiles, a light circle, and one dark tone for the sign and every ring. Then the ground around the circle.
TONES = {
    "blue": ("#3d86f4", "#93bffb", "#2355bd", "#35b3d6"),
    "red": ("#e2475a", "#ffa49c", "#b02540", "#6d4054"),
    "green": ("#35ab5e", "#9fdfa6", "#1a7340", "#6fb648"),
    "yellow": ("#f5b62f", "#ffe195", "#a8640f", "#dfa662"),
}
WHITE = screen("#ffffff")
GRASS, GRASS_DARK, WOOD = screen("#6fb648"), screen("#3f8a43"), screen("#8a5a3a")
TRAY, TRAY_RADIUS = Vector((-3.6, -3.6, 0)), 1.4  # flat spot for the die roll in a grove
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
    b.add(*lathe([(TRAY_RADIUS + .06, -.08), (TRAY_RADIUS + .06, 0), (TRAY_RADIUS - .15, 0), (.02, 0)], 40), PAINTED, mix(STONE, STONE_LIGHT, .9), matrix=m)
    b.add(*tube([(math.cos(a) * (TRAY_RADIUS + .03), math.sin(a) * (TRAY_RADIUS + .03), .01)
                 for a in (2 * math.pi * k / 40 for k in range(40))], .035, 5, closed=True), METAL, GOLD, matrix=m, sharp=80)
    for k in range(12):
        mid, half, verts = 2 * math.pi * k / 12, math.pi / 12 - .02, []
        for i in range(3):
            a = mid - half + half * i
            verts += [polar(r, a, z) for r, z in ((TRAY_RADIUS + .05, -.08), (TRAY_RADIUS + .32, -.08),
                                                  (TRAY_RADIUS + .32, .07), (TRAY_RADIUS + .05, .07))]
        faces = [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(2) for j in range(4)]
        b.add(verts, faces + [(0, 1, 2, 3), (8, 9, 10, 11)], PAINTED, mix(STONE, STONE_LIGHT, k % 3 / 2),
              bevel=.03, sharp=30, matrix=m)


def stone(b, rng, at, s, low=STONE, high=STONE_LIGHT):
    b.add(*lathe([(s, 0), (s * .95, s * .5), (s * .5, s * .85), (.02, s * .9)], 7,
                 lambda a, i: (1 + .12 * math.sin(2 * a + 1), 0)), PAINTED,
          mix(low, high, rng.random()), matrix=Matrix.Translation(at), sharp=25)


def grass(b, rng, at):
    for _ in range(3):
        a = rng.uniform(0, 6.28)
        tip = at + Vector((.10 * math.cos(a), .10 * math.sin(a), rng.uniform(.14, .24)))
        b.add(*tuft(at, tip, .035, .012, (math.sin(a), 1, 0)), PAINTED, GRASS_DARK, sharp=75)


def tree(b, x, y, s, tone):
    m = Matrix.Translation((x, y, -.06)) @ Matrix.Scale(s, 4)
    b.add(*lathe([(.13, 0), (.09, .15), (.08, .45)], 8), PAINTED, WOOD, matrix=m)
    for r, z, h in ((.52, .32, .55), (.41, .66, .50), (.28, 1.0, .48)):
        b.add(*lathe([(r * .6, z + .03), (r, z), (r * .55, z + h * .5), (.02, z + h)], 9,
                     lambda a, i: (1 + .08 * math.cos(3 * a), 0)), PAINTED,
              lambda p, z=z, h=h: mix(mix(tone, GRASS_DARK, .25), tone, (p.z - z) / h * 1.6), matrix=m, sharp=50)


def spot(x, y, z=GROUND):
    """Place in the corner, measured from its centre."""
    return MID + Vector((x, y, z))


def ground(b, color):
    """Finely divided, so that the soft shadows of the tiles around stay at its edges."""
    n, low, size = 16, -7.44, 5.88
    v = [(low + size * i / n, low + size * j / n, GROUND) for j in range(n + 1) for i in range(n + 1)]
    f = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(n) for i in range(n)]
    b.add(v, f, PAINTED, color)


def blob(b, at, radii, color, height=.012, seg=14, wave=.10, phase=0.0):
    """Flat round patch on the ground."""
    v, f = lathe([(1, 0), (.94, 1), (.02, 1)], seg, lambda a, i: (1 + wave * math.sin(3 * a + phase), 0))
    b.add([(x * radii[0], y * radii[1], z * height) for x, y, z in v], f, PAINTED, color, matrix=Matrix.Translation(at), sharp=40)


def lily_pad(b, at, r, turn, color):
    """Leaf on the water with a notch."""
    n, gap = 14, .32
    rim = [(r * math.cos(turn + gap + (2 * math.pi - 2 * gap) * k / n), r * math.sin(turn + gap + (2 * math.pi - 2 * gap) * k / n)) for k in range(n + 1)]
    v = [(0, 0, .035)] + [(x, y, .035) for x, y in rim] + [(0, 0, 0)] + [(x * .94, y * .94, 0) for x, y in rim]
    m = n + 2
    f = [(0, k, k + 1) for k in range(1, n + 1)] + [(k, m + k, m + k + 1, k + 1) for k in range(1, n + 1)] \
        + [(0, m, m + 1, 1), (0, n + 1, m + n + 1, m)]
    b.add(v, f, PAINTED, color, matrix=Matrix.Translation(at), sharp=30)


def lily(b, at, s, tone):
    for ring, (count, lean, size) in enumerate(((7, .55, 1), (5, 1.05, .75))):
        for k in range(count):
            a = 2 * math.pi * (k + .5 * ring) / count
            tip = Vector((math.cos(a) * math.cos(lean), math.sin(a) * math.cos(lean), math.sin(lean))) * .24 * s * size
            b.add(*tuft(at, at + tip, .062 * s, .02 * s, (0, 0, 1)), PAINTED, mix(tone, WHITE, .45 * ring), sharp=60)
    b.add(*ball(at + Vector((0, 0, .07 * s)), (.05 * s,) * 3, 8, 4), PAINTED, screen("#ffd45c"), sharp=80)


def water(b, rng):
    light, leaf, leaf2 = screen("#8fe0ee"), screen("#4fae5c"), screen("#76c56a")
    # Quiet ripples along the narrow edges and in the corners.
    for x, y, r, a0 in ((-2.05, 2.62, .30, .3), (2.62, -1.75, .28, 3.4), (-2.66, -1.45, .26, 1.9), (1.55, -2.66, .30, .2),
                        (1.75, 2.62, .26, 2.8), (2.68, 1.60, .24, 4.6)):
        arc = [spot(x + r * math.cos(a0 + 1.5 * k / 8), y + r * math.sin(a0 + 1.5 * k / 8), GROUND + .002) for k in range(9)]
        b.add(*tube(arc, lambda t: .004 + .020 * math.sin(math.pi * t), 5), PAINTED, light, sharp=80)
    for x, y, r, turn, tone in ((-2.42, -2.38, .36, .6, leaf), (-2.62, -1.78, .17, 2.2, leaf2), (2.36, -2.42, .33, 2.4, leaf), (2.66, -1.98, .16, 4.4, leaf2),
                                (-2.40, 2.36, .30, 5.2, leaf2), (2.40, 2.42, .34, 3.9, leaf), (1.95, 2.68, .16, 1.0, leaf2)):
        lily_pad(b, spot(x, y), r, turn, tone)
    for x, y, s, tone in ((-2.46, -2.42, 1.25, "#ff9cc4"), (2.44, -2.36, 1.1, "#ffffff"), (2.46, 2.46, 1.1, "#ff9cc4")):
        lily(b, spot(x, y, -.01), s, screen(tone))


def rock(b, rng, at, s):
    stone(b, rng, at, s, screen("#4b2f42"), screen("#5d3b4f"))


def lava(b, rng):
    glow, core = screen("#ff8a3a"), screen("#ffd05a")
    for x, y, rx, ry, p in ((2.38, -2.40, .40, .34, 0), (-2.36, 2.40, .42, .32, 1), (2.42, 2.40, .36, .38, 2),
                            (-2.62, -1.45, .11, .26, 3), (1.45, -2.66, .26, .10, .5), (-1.45, -2.66, .22, .09, 2.5), (2.67, .95, .08, .24, 1.2)):
        blob(b, spot(x, y), (rx * 1.22, ry * 1.22), screen("#4b2f42"), .008, phase=p)
        blob(b, spot(x, y), (rx, ry), glow, .016, phase=p)
        if rx > .3:
            blob(b, spot(x - .03, y - .03), (rx * .55, ry * .55), core, .022, phase=p + 1)
    # A small volcano in the outer corner.
    at = Matrix.Translation(spot(-2.38, -2.38))
    b.add(*lathe([(.50, 0), (.36, .20), (.24, .46), (.19, .52), (.13, .50), (.02, .46)], 9, lambda a, i: (1 + .07 * math.sin(3 * a), 0)), PAINTED,
          lambda c: mix(screen("#5b394c"), screen("#86505a"), c.z / .5), matrix=at, sharp=35)
    b.add(*lathe([(.175, .47), (.15, .53), (.02, .55)], 9), PAINTED, glow, matrix=at)
    for a, low in ((.5, .16), (2.4, .28)):
        run = [polar(r, a, z) for r, z in ((.17, .53), (.23, .50), (.27, .42), (.27 + (.42 - low) * .45, low))]
        b.add(*tube(run, .042, 6), PAINTED, glow, matrix=at, sharp=80)
    for x, y, s in ((2.02, -2.68, .13), (2.70, -2.02, .11), (-1.96, 2.66, .12), (-2.70, 2.02, .12), (2.70, 2.04, .10), (-1.86, -2.62, .13)):
        rock(b, rng, spot(x, y), s)


def bush(b, at, s, tone):
    for x, y, r in ((-.16, 0, .20), (.15, .04, .18), (0, -.10, .22), (.01, .10, .23)):
        b.add(*ball(at + Vector((x, y, r * .75)) * s, (r * s, r * s, r * s * .95), 9, 6), PAINTED,
              lambda c, z0=at.z: mix(mix(tone, GRASS_DARK, .55), tone, (c.z - z0) / (.38 * s)), sharp=80)


def mushroom(b, at, s):
    m = Matrix.Translation(at) @ Matrix.Scale(s, 4)
    b.add(*lathe([(.05, 0), (.04, .16)], 7), PAINTED, screen("#f6ecd8"), matrix=m)
    b.add(*lathe([(.05, .14), (.15, .15), (.12, .22), (.02, .27)], 10), PAINTED, screen("#d9589a"), matrix=m, sharp=60)


def meadow(b, rng):
    tree(b, *spot(-2.38, -2.38).xy, .72, screen("#3f9f57"))
    for x, y, s in ((2.42, -2.42, 1.15), (-2.44, 2.42, 1.05), (2.44, 2.44, 1.1)):
        bush(b, spot(x, y), s, screen("#58b45a"))
    for x, y, s in ((1.92, -2.62, 1.0), (-2.66, 1.92, .9), (2.66, 1.90, .9), (-1.80, -2.60, 1.0)):
        mushroom(b, spot(x, y), s)
    for x, y in ((-2.62, -1.65), (1.45, -2.62), (2.62, -1.60), (-1.80, 2.62), (1.75, 2.62), (-2.68, .9), (2.70, -.8)):
        grass(b, rng, spot(x, y))


def mountain(b, at, s):
    """Three layers of rock on top of each other."""
    m = Matrix.Translation(at) @ Matrix.Scale(s, 4)
    for r, low, high, x, tone in ((.52, 0, .26, 0, "#97653c"), (.38, .24, .54, .05, "#bd8549"), (.23, .52, .84, -.02, "#e6b26a")):
        b.add(*lathe([(r, low), (r * .93, high - .05), (r * .80, high), (.02, high)], 7, lambda a, i, x=x: (1 + .10 * math.sin(2 * a + 9 * x), 0)),
              PAINTED, screen(tone), matrix=m @ Matrix.Translation((x, 0, 0)), sharp=25)


def amber(b, at, s):
    for x, y, h, r, lean in ((0, .04, .46, .10, 0), (-.13, -.02, .30, .075, -.35), (.13, -.03, .26, .07, .4)):
        m = Matrix.Translation(at + Vector((x, y, 0)) * s) @ Matrix.Rotation(lean, 4, "Y") @ Matrix.Scale(s, 4)
        b.add(*lathe([(r * .75, 0), (r, h * .6), (.01, h)], 6), PAINTED,
              lambda c, h=h: mix(screen("#ffb02a"), screen("#ffe79a"), c.z / h), matrix=m, sharp=10)


def earth(b, rng):
    soil, rock_dark, rock_light = screen("#ac7848"), screen("#a06c40"), screen("#c08a55")
    for x, y, rx, ry, p in ((2.34, -2.44, .50, .30, 0), (-2.40, 2.42, .46, .32, 1), (2.42, 2.38, .38, .42, 2), (-1.50, -2.66, .34, .10, 1),
                            (-2.67, -1.30, .10, .32, 2), (2.69, -1.25, .09, .30, 0), (-1.30, 2.68, .30, .09, .5)):
        blob(b, spot(x, y), (rx, ry), soil, .010, wave=.08, phase=p)
    mountain(b, spot(-2.36, -2.36), .88)
    amber(b, spot(2.44, -2.40), 1.4)
    amber(b, spot(-2.50, 2.44), 1.2)
    for x, y, s in ((2.44, 2.44, .27), (2.08, 2.66, .13), (1.96, -2.66, .13), (-2.02, 2.66, .13), (-2.68, 2.02, .11), (-1.80, -2.64, .13), (2.70, -1.92, .11)):
        stone(b, rng, spot(x, y), s, rock_dark, rock_light)
    for x, y in ((2.68, 1.92), (1.68, -2.66), (-2.66, -1.72), (-1.80, 2.62)):
        grass(b, rng, spot(x, y))


LANDSCAPES = {"blue": water, "red": lava, "green": meadow, "yellow": earth}


def sign(mats, name, parent, at, color, size, ring):
    """Separate object, so that the game can turn it towards the viewer."""
    b = Builder(name, mats)
    b.add(*strokes(SIGNS[color], size, size * .135, .008), PAINTED, screen(TONES[color][2]))
    if ring:
        path = [(ring * math.cos(a), ring * math.sin(a), 0) for a in (2 * math.pi * k / 32 for k in range(32))]
        b.add(*tube(path, .026, 5, closed=True), PAINTED, screen(TONES[color][2]), sharp=80)
    obj = b.finish(ao_strength=0)
    obj.location, obj.parent = at, parent


def build_side(mats, color):
    b = Builder("Side", mats)
    main, light, ring, land = (screen(tone) for tone in TONES[color])
    b.transform = FIT
    ground(b, land)
    LANDSCAPES[color](b, random.Random(7))

    # Light circle in a raised ring, with a flat centre for the die.
    m = Matrix.Translation(MID)
    b.add(*lathe([(BASE_RADIUS, -.08), (BASE_RADIUS, 0), (2.62, .03), (2.44, .03), (2.40, -.03), (.02, -.03)], 64), PAINTED, ring, matrix=m, sharp=40)
    v, f = lathe([(2.40, -.06), (2.40, -.012), (2.25, -.012), *((r / 100, -.012) for r in range(210, 70, -10)), (.70, -.012), (.70, -.06), (2.40, -.06)], 64)
    b.add(v, f[:-2], PAINTED, light, matrix=m)
    b.add(*lathe([(CENTRE_RADIUS, -.05), (CENTRE_RADIUS, 0), (.60, 0), (.02, 0)], 48), PAINTED, mix(light, WHITE, .35), matrix=m)
    b.add(*tube([(math.cos(a) * CENTRE_RADIUS, math.sin(a) * CENTRE_RADIUS, .002) for a in (2 * math.pi * k / 48 for k in range(48))],
                .035, 5, closed=True), PAINTED, ring, matrix=m, sharp=80)
    b.transform = None
    nodes = {}
    for k, (x, y) in enumerate(((-SLOT, -SLOT), (SLOT, -SLOT), (-SLOT, SLOT), (SLOT, SLOT))):
        nodes[f"StartBase_{k}"] = CORNER + Vector((x, y, .05))
        p = Matrix.Translation(CORNER + Vector((x, y, -.01))) @ Matrix.Diagonal((PLATE_SCALE, PLATE_SCALE, 1, 1))
        b.add(*lathe([(.62, -.05), (.62, .02), (.56, .06), (.01, .06)], 28), PAINTED, screen("#bcb3dc"), matrix=p, sharp=40)
        b.add(*tube([(.575 * math.cos(t), .575 * math.sin(t), .045) for t in (2 * math.pi * j / 28 for j in range(28))],
                    .028, 5, closed=True), PAINTED, ring, matrix=p, sharp=80)

    # Start tile and home: a raised strip with a golden edge and a round place for every pawn.
    tile(b, START, light)
    v, f = block(-.47, HOME[-1].y - .47, .47, HOME[0].y + .47, -.16, .02)
    b.add(v, f, METAL, GOLD, bevel=.045, sharp=30)
    for k, at in enumerate(HOME):
        v, f = block(-.41, at.y - .455, .41, at.y + .455, 0, HOME_HEIGHT)
        b.add(v, f, PAINTED, main, bevel=.02, sharp=30)
        nodes[f"Home_{k}"] = at = at + Vector((0, 0, HOME_HEIGHT))
        b.add(*lathe([(.36, -.01), (.36, .004), (.31, .006), (.30, .002), (.02, .002)], 32), PAINTED,
              lambda c: light if c.xy.length < .305 else ring, matrix=Matrix.Translation(at), sharp=40)

    obj = b.finish(ao_distance=.45, ao_strength=.5)
    add_nodes(obj, nodes)
    sign(mats, "SignBase", obj, CORNER + Vector((0, 0, -.006)), color, .38, 0)
    sign(mats, "SignStart", obj, START, color, .21, .36)
    return obj


def build_grove(mats):
    b, rng = Builder("Side", mats), random.Random(11)
    b.transform = FIT
    ground(b, GRASS)
    die_tray(b, Matrix.Translation(TRAY))
    for x, y, s in TREES:
        tree(b, x, y, s, mix(screen("#3f9f57"), screen("#2f8a6a"), rng.random()))
    low = Vector((0, 0, GROUND))
    for _ in range(8):
        stone(b, rng, scatter(rng, .3) + low, rng.uniform(.12, .28))
    for _ in range(16):
        grass(b, rng, scatter(rng, .1) + low)
    for _ in range(4):
        mushroom(b, scatter(rng, .2) + low, rng.uniform(.8, 1.2))
    b.transform = None
    tile(b, START, SAND2)
    for at in HOME:
        tile(b, at, STONE)
    return b.finish(ao_distance=.45, ao_strength=.5)


SIDES = {**{color: lambda mats, color=color: build_side(mats, color) for color in TONES}, "grove": build_grove}
