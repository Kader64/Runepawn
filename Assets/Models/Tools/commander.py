"""Oracle, the commander: a blindfolded seer with a crystal orb. The origin is under the feet, the height is about 2."""
import math

from mathutils import Matrix, Vector

from heads import GOLD, NECK_RADIUS
from meshkit import (METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, ball, band, curve, frame, glyph, lathe, mix, on_ball,
                     polar, shell, srgb, tube, tuft)


def build_oracle(mats):
    b = Builder("Commander_Oracle", mats)
    robe, robe_dark = srgb("#efe6d6"), srgb("#b9a6b8")
    violet, violet_dark = srgb("#6b3fa8"), srgb("#38205f")
    skin, hair, stone = srgb("#a86a48"), srgb("#e9ecf7"), srgb("#8d93a8")

    # Octagonal dais with glowing signs.
    b.add(*lathe([(.66, 0), (.66, .11), (.60, .15), (.02, .15)], 8), PAINTED, stone, bevel=.015, sharp=25)
    b.add(*lathe([(.53, .14), (.53, .20), (.49, .23), (.02, .23)], 32), METAL, GOLD)
    for k in range(8):
        a = 2 * math.pi * (k + .5) / 8
        b.add(*glyph(k, .036, .0075, .003), RUNE, WHITE, matrix=frame(polar(.612, a, .055), polar(1, a, 0), (0, 0, 1)))

    # Robe with pleats, violet overcoat open at the front.
    b.add(*lathe([(.44, .22), (.36, .36), (.27, .62), (.20, .86), (.19, .96), (.22, 1.10), (.12, 1.24)], 40,
                 lambda a, i: (1 + (.05 if i < 3 else .02) * math.cos(14 * a), 0)), PAINTED,
          lambda p: mix(robe_dark, robe, (p.z - .2) / .4), sharp=70)
    cols, rows = 48, 8

    def coat(u, v):
        gap = .62 - .30 * v
        a = gap + (2 * math.pi - 2 * gap) * u
        r = .205 + .275 * (1 - v) ** 1.7 + .022 * (1 - v) * math.cos(9 * a)
        return polar(r, a, .245 + .93 * v)

    verts = [coat(c / cols, r / rows) for r in range(rows + 1) for c in range(cols + 1)]
    w = cols + 1
    b.add(verts, [(r * w + c, r * w + c + 1, r * w + w + c + 1, r * w + w + c) for r in range(rows) for c in range(cols)],
          PAINTED, lambda p: mix(violet_dark, violet, (p.z - .2) / .6), solid=.02, sharp=60)
    edge = [coat(0, 1 - i / rows) for i in range(rows)] + [coat(c / cols, 0) for c in range(cols + 1)] \
        + [coat(1, i / rows) for i in range(1, rows + 1)]
    b.add(*tube(edge, .017, 5), METAL, GOLD, sharp=80)
    # Sash in the player colour.
    b.add(*lathe([(.19, .80), (.222, .81), (.218, .91), (.18, .92)], 28), PLAYER, WHITE)
    for x, k in ((-.055, 1), (.055, .8)):
        b.add([(x - .045, -.215, .84), (x + .045, -.215, .84), (x * 1.5 + .062, -.385, .84 - .46 * k),
               (x * 1.5, -.405, .78 - .46 * k), (x * 1.5 - .062, -.385, .84 - .46 * k)], [(0, 1, 2, 3, 4)], PLAYER, WHITE, solid=.014)
    b.add(*lathe([(.060, -.01), (.064, .012), (.046, .024)], 8), METAL, GOLD, sharp=20,
          matrix=Matrix.Translation((0, -.222, .86)) @ Matrix.Rotation(math.radians(88), 4, "X"))

    # Wide sleeves, hands and the floating orb.
    for side in (1, -1):
        flip = Matrix.Scale(side, 4, (1, 0, 0))
        path = curve((.17, .0, 1.12), (.42, -.06, .84), (.20, -.40, .92), 8)
        b.add(*tube(path, lambda t: .080 + .062 * t, 12), PAINTED, lambda p: mix(violet_dark, violet, (p.z - .75) / .3),
              matrix=flip, sharp=60)
        cuff = path[-1]
        end = frame(cuff, path[-1] - path[-2], (0, 0, 1))
        ring = [end @ Vector((.144 * math.sin(t), .144 * math.cos(t), 0)) for t in (2 * math.pi * k / 16 for k in range(16))]
        b.add(*tube(ring, .017, 5, closed=True), METAL, GOLD, matrix=flip, sharp=80)
        b.add(*ball((.155, -.455, .935), (.058, .070, .042), 12, 7), PAINTED, skin, matrix=flip, sharp=80)
        for k in range(4):
            b.add(*tube(curve((.165 - k * .022, -.50 + k * .004, .94), (.135 - k * .026, -.565, .93), (.105 - k * .020, -.575, .985), 4),
                        .016, 6), PAINTED, skin, matrix=flip, sharp=80)
    b.add(*ball((0, -.53, 1.13), (.135, .135, .135), 20, 12), RUNE, WHITE, sharp=80)
    for tilt in (18, -38):
        m = Matrix.Translation((0, -.53, 1.13)) @ Matrix.Rotation(math.radians(tilt), 4, "Y") @ Matrix.Rotation(.35, 4, "X")
        b.add(*tube([(.185 * math.cos(t), .185 * math.sin(t), 0) for t in (2 * math.pi * k / 28 for k in range(28))],
                    .012, 5, closed=True), METAL, GOLD, matrix=m, sharp=80)

    # Shoulder cape in the player colour and collar.
    v, f = lathe([(.330, 1.045), (.285, 1.125), (.205, 1.200), (.125, 1.245)], 40,
                 lambda a, i: (1, -.05 * abs(math.sin(4 * a)) if i == 0 else 0))
    b.add(v, f[:-2], PLAYER, lambda p: mix((.75,) * 3, WHITE, (p.z - 1.0) / .12), solid=.02, sharp=60)
    b.add(*tube([polar(.330, a, 1.045 - .05 * abs(math.sin(4 * a))) for a in (2 * math.pi * k / 40 for k in range(40))],
                .014, 5, closed=True), METAL, GOLD, sharp=80)
    b.add(*lathe([(.13, 1.22), (.165, 1.235), (.160, 1.275), (.115, 1.285)], 24), METAL, GOLD)

    # Head: long pale hair, blindfold with a glowing eye, hood and a halo of signs.
    b.transform = Matrix.Translation((0, -.01, 1.24))
    b.add(*lathe([(NECK_RADIUS * .8, -.02), (NECK_RADIUS * .8, .16)], 14), PAINTED, skin)
    c, r = (0, 0, .28), (.205, .200, .235)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*tuft((0, -.185, .300), (0, -.232, .205), .026, .022, (0, -1, 0)), PAINTED, srgb("#96583a"), sharp=80)
    b.add(*band(c, r, .062, lambda u: .112 + .022 * u * u, lambda u: .136 + .006 * u * u, .006, 8, 2), PAINTED, srgb("#7a2f45"), sharp=80)
    b.add(*band(c, r, .196, lambda u: .262 + .012 * u * u, lambda u: .358 - .008 * u * u, .012, 18, 3), PAINTED, violet_dark, solid=.012)
    at, n = on_ball(c, r, 0, .312, .020)
    m = frame(at, n, (0, 0, 1))
    lid = [(.085 * math.cos(t), .034 * math.sin(t) * abs(math.sin(t)) ** .3, .004) for t in (2 * math.pi * k / 16 for k in range(16))]
    b.add(*tube(lid, .0075, 5, closed=True), METAL, GOLD, matrix=m, sharp=80)
    b.add(*ball((0, 0, .004), (.030, .030, .014), 12, 6), RUNE, WHITE, matrix=m, sharp=80)
    for x, y, z, tx, ty, tz, wd in ((.135, -.115, .40, .215, -.165, -.13, .060), (.175, -.06, .38, .285, -.09, -.05, .070)):
        b.add(*tuft((x, y, z), (tx, ty, tz), wd, .040, (.6, -1, 0), .03), PAINTED, hair, sharp=75, mirror=True)
    b.add(*tuft((.0, -.165, .475), (.165, -.150, .345), .060, .035, (.3, -1, .4), .03), PAINTED, hair, sharp=75, mirror=True)
    v, f, rim = shell((0, .03, .300), (.262, .250, .285), 54,
                      warp=lambda p: p + Vector((0, .10, .05)) * max(0, (p.z - .42) / .16) * max(0, (p.y + .1) / .3))
    b.add(v, f, PAINTED, lambda p: mix(violet, violet_dark, (p.y + .02) / .4), sharp=75)
    b.add(*tube(rim, .018, 6, closed=True), METAL, GOLD, sharp=80)
    halo = Matrix.Translation((0, .235, .36)) @ Matrix.Rotation(math.radians(90), 4, "X")
    b.add(*tube([(.43 * math.cos(t), .43 * math.sin(t), 0) for t in (2 * math.pi * k / 48 for k in range(48))],
                .018, 6, closed=True), METAL, GOLD, matrix=halo, sharp=80)
    for k in range(9):
        a = math.radians(-100 + 25 * k)
        spot = Matrix.Translation((.43 * math.sin(a), .43 * math.cos(a), .0)) @ Matrix.Rotation(-a, 4, "Z")
        b.add(*lathe([(.062, -.014), (.062, .014), (.050, .020)], 8), METAL, GOLD, matrix=halo @ spot, sharp=30)
        b.add(*glyph(k, .034, .0085, .005), RUNE, WHITE, matrix=halo @ spot @ Matrix.Translation((0, 0, .020)))
    return b.finish()
