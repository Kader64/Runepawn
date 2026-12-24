"""Commanders. The origin is under the feet, the height is about 2."""
import math

from mathutils import Matrix, Vector

from heads import GOLD, NECK_RADIUS, eye
from meshkit import (METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, ball, band, curve, frame, glyph, lathe, mix, on_ball,
                     polar, shell, srgb, tube, tuft)


def dais(b):
    """Octagonal dais with glowing signs, the same under every commander."""
    b.add(*lathe([(.66, 0), (.66, .11), (.60, .15), (.02, .15)], 8), PAINTED, srgb("#8d93a8"), bevel=.015, sharp=25)
    b.add(*lathe([(.53, .14), (.53, .20), (.49, .23), (.02, .23)], 32), METAL, GOLD)
    for k in range(8):
        a = 2 * math.pi * (k + .5) / 8
        b.add(*glyph(k, .036, .0075, .003), RUNE, WHITE, matrix=frame(polar(.612, a, .055), polar(1, a, 0), (0, 0, 1)))


def build_oracle(mats):
    """A blindfolded seer with a crystal orb."""
    b = Builder("Commander_Oracle", mats)
    robe, robe_dark = srgb("#efe6d6"), srgb("#b9a6b8")
    violet, violet_dark = srgb("#6b3fa8"), srgb("#38205f")
    skin, hair = srgb("#a86a48"), srgb("#e9ecf7")

    dais(b)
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


def build_herald(mats):
    """A young herald in a feathered hat, who calls the pawns with a long horn."""
    b = Builder("Commander_Herald", mats)
    coat, coat_dark = srgb("#1f7a78"), srgb("#0e3f49")
    linen, linen_dark, boot = srgb("#f4ead6"), srgb("#c9b594"), srgb("#5a3723")
    skin, hair = srgb("#f0c09a"), srgb("#a8501f")
    dais(b)

    # Boots, puffed breeches and a flared coat.
    for side in (1, -1):
        m = Matrix.Translation((side * .125, 0, 0))
        b.add(*lathe([(.105, .22), (.100, .34), (.092, .46), (.125, .54), (.118, .57), (.05, .57)], 14), PAINTED,
              lambda p: mix(srgb("#3a2217"), boot, (p.z - .22) / .25), matrix=m, sharp=60)
        b.add(*ball((0, -.070, .265), (.090, .150, .060), 12, 6), PAINTED, boot, matrix=m, sharp=80)
        b.add(*ball((0, 0, .640), (.140, .145, .125), 14, 8), PAINTED, linen_dark, matrix=m, sharp=80)
    b.add(*lathe([(.370, .52), (.330, .60), (.245, .80), (.225, .92), (.255, 1.06), (.215, 1.17), (.12, 1.24)], 40,
                 lambda a, i: (1 + (.045 if i < 2 else .012) * math.cos(10 * a), .05 * math.cos(a) if i == 0 else 0)), PAINTED,
          lambda p: mix(coat_dark, coat, (p.z - .5) / .4), sharp=70)
    b.add(*tube([polar(.370 * (1 + .045 * math.cos(10 * a)), a, .52 + .05 * math.cos(a)) for a in (2 * math.pi * k / 40 for k in range(40))], .017, 5, closed=True),
          METAL, GOLD, sharp=80)
    # Tabard in the player's colour with the six pips of the die.
    front = [(-.150, -.240, 1.17), (.150, -.240, 1.17), (.155, -.292, 1.05), (.165, -.312, .90), (.205, -.440, .50), (0, -.460, .42), (-.205, -.440, .50),
             (-.165, -.312, .90), (-.155, -.292, 1.05)]
    b.add(front, [(0, 1, 2, 8), (8, 2, 3, 7), (7, 3, 4, 5, 6)], PLAYER, WHITE, solid=.022, sharp=60)
    b.add(*tube([front[k] for k in (1, 2, 3, 4, 5, 6, 7, 8, 0)], .014, 5), METAL, GOLD, sharp=80)
    for x in (-.070, .070):
        for k in range(3):
            z = .775 - .095 * k
            y = -.324 - .32 * (.90 - z)
            b.add(*ball((x, y, z), (.031, .013, .031), 10, 5), METAL, GOLD, sharp=80)
    b.add(*lathe([(.238, .885), (.262, .895), (.262, .945), (.238, .955)], 28, lambda a, i: (1 + .06 * max(0, math.cos(a)) ** 3, 0)), PAINTED, boot, sharp=60)
    b.add(*lathe([(.050, -.01), (.054, .014), (.036, .026)], 6), RUNE, WHITE, sharp=20,
          matrix=Matrix.Translation((0, -.318, .920)) @ Matrix.Rotation(math.radians(88), 4, "X"))

    # Short cape on the back, puffed shoulders.
    cols, rows = 18, 6
    cape = []
    for r in range(rows + 1):
        for k in range(cols + 1):
            a = math.radians(95 + 170 * k / cols)
            cape.append(polar(.268 + .225 * (r / rows) ** 1.1 + .018 * (r / rows) * math.cos(a * 11), a, 1.17 - .80 * r / rows))
    w = cols + 1
    b.add(cape, [(r * w + k, r * w + k + 1, r * w + w + k + 1, r * w + w + k) for r in range(rows) for k in range(cols)], PLAYER,
          lambda p: mix((.65,) * 3, WHITE, (p.z - .35) / .6), solid=.022, sharp=60)
    b.add(*tube(cape[-w:], .016, 5), METAL, GOLD, sharp=80)
    for side in (1, -1):
        flip = Matrix.Scale(side, 4, (1, 0, 0))
        v, f = ball((.265, 0, 1.080), (.120, .125, .115), 16, 8)
        b.add(v, f, PAINTED, [linen if (k % 16) % 4 < 2 else coat for k in range(len(f))], matrix=flip, sharp=80)

    # The horn points up to the side, with a banner. The right hand holds it at the mouth, the left one from below.
    mouth, tip = Vector((-.030, -.275, 1.415)), Vector((-.560, -.720, 1.800))
    axis = (tip - mouth).normalized()
    b.add(*tube([mouth, mouth.lerp(tip, .5), tip], lambda t: .022 + .010 * t, 10), METAL, GOLD, sharp=80)
    bell = frame(tip, axis, (0, 0, 1))
    v, f = lathe([(.030, -.06), (.040, .02), (.070, .10), (.150, .165), (.162, .172), (.140, .165), (.050, .08), (.01, .04)], 22)
    b.add(v, f, METAL, lambda p: mix(srgb("#8a4d12"), GOLD, (.18 - abs(p.z - .17)) / .10 if p.xy.length < .13 and p.z > .06 else 1), matrix=bell, sharp=60)
    for t in (.02, .30, .62, .94):
        b.add(*lathe([(.030, -.014), (.043, 0), (.030, .014)], 12), METAL, srgb("#ffdf8a"), matrix=frame(mouth.lerp(tip, t), axis, (0, 0, 1)), sharp=80)
    top = [mouth.lerp(tip, t) - Vector((0, 0, .03)) for t in (.34, .46, .58, .70, .84)]
    drop = [Vector((0, .018 * math.sin(k * 1.7), -d)) for k, d in enumerate((.30, .36, .27, .36, .30))]
    cloth = top + [p + d for p, d in zip(top, drop)]
    b.add(cloth, [(k, k + 1, k + 6, k + 5) for k in range(4)], PLAYER, WHITE, solid=.014, sharp=60)
    b.add(*tube(cloth[5:], .011, 5), METAL, GOLD, sharp=80)
    for hand, shoulder, elbow in ((mouth.lerp(tip, .22), (-.270, -.02, 1.08), (-.470, -.200, .960)), (mouth.lerp(tip, .10), (.270, -.02, 1.08), (.400, -.330, 1.000))):
        path = curve(shoulder, elbow, hand - Vector((0, -.015, .045)), 8)
        b.add(*tube(path, lambda t: .080 - .022 * t, 10), PAINTED, lambda p: mix(coat_dark, coat, (p.z - .95) / .2), sharp=70)
        cuff = frame(path[-1], path[-1] - path[-2], (0, 0, 1))
        b.add(*lathe([(.060, -.050), (.086, -.030), (.080, .020), (.050, .024)], 12), PAINTED, linen, matrix=cuff, sharp=60)
        b.add(*ball(hand - Vector((0, 0, .008)), (.060, .056, .054), 11, 6), PAINTED, skin, sharp=80)

    # Ruff, a smiling head with full cheeks, wavy hair.
    b.add(*lathe([(.10, 1.205), (.235, 1.215), (.245, 1.245), (.10, 1.275)], 36, lambda a, i: (1 + .07 * math.cos(12 * a) * (i in (1, 2)), 0)), PAINTED, linen, sharp=50)
    b.transform = Matrix.Translation((0, -.01, 1.24))
    c, r = (0, 0, .265), (.218, .210, .230)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((.105, -.150, .185), (.072, .068, .060), 12, 7), PAINTED, srgb("#f3b08c"), sharp=80, mirror=True)
    b.add(*ball((0, -.222, .262), (.032, .036, .030), 10, 6), PAINTED, srgb("#e2a07c"), sharp=80)
    eye(b, c, r, .086, .300, .046, srgb("#2c8f8a"))
    b.add(*tuft((.042, -.196, .400), (.160, -.142, .385), .018, .016, (.3, -1, .4), .030), PAINTED, hair, sharp=75, mirror=True)
    for i in range(11):
        a = math.radians(72 + i * 21.6)
        b.add(*tuft(polar(.175, a, .360), polar(.275, a + .10, .060 + .03 * (i % 2)), .075, .050, polar(1, a, .2), .045), PAINTED,
              hair if i % 2 else srgb("#c9702f"), sharp=75)
    # Beret, tilted, with a brooch and a long feather in the player's colour.
    seat = Matrix.Translation((.015, .015, .415)) @ Matrix.Rotation(math.radians(13), 4, "Y") @ Matrix.Rotation(math.radians(-7), 4, "X")
    b.add(*lathe([(.205, -.030), (.222, 0), (.300, .035), (.318, .075), (.255, .130), (.110, .160), (.01, .165)], 28,
                 lambda a, i: (1 + .035 * math.cos(9 * a) * (2 <= i <= 4), 0)), PAINTED, lambda p: mix(coat_dark, coat, p.z / .10), matrix=seat, sharp=70)
    b.add(*tube([polar(.216, 2 * math.pi * k / 26, -.012) for k in range(26)], .021, 6, closed=True), METAL, GOLD, matrix=seat, sharp=80)
    brooch = seat @ Matrix.Translation((.135, -.200, .030)) @ Matrix.Rotation(math.radians(78), 4, "X")
    b.add(*lathe([(.052, -.02), (.052, .016), (.030, .026)], 12), METAL, GOLD, matrix=brooch, sharp=50)
    b.add(*ball((0, 0, .026), (.024, .024, .014), 9, 5), RUNE, WHITE, matrix=brooch, sharp=80)
    quill = [seat @ p for p in curve((.140, -.190, .050), (.300, -.060, .420), (.250, .400, .330), 9)]
    b.add(*tube(quill, lambda t: .012 * (1 - .7 * t), 5), PAINTED, linen, sharp=80)
    for k in range(1, 9):
        at, ahead = quill[k], (quill[k + 1] - quill[k - 1]).normalized()
        out = ahead.cross(Vector((1, 0, 0))).normalized()
        size = .125 * math.sin(math.pi * (k + 1.2) / 11)
        for s in (1, -1):
            b.add(*tuft(at - ahead * .01, at + out * s * size + ahead * .100, .056, .016, (1, 0, 0)), PLAYER, ((1,) * 3, (.82,) * 3)[k % 2], sharp=75)
    b.add(*tuft(quill[8], quill[9] + (quill[9] - quill[8]) * 1.1, .040, .014, (1, 0, 0)), PLAYER, WHITE, sharp=75)
    return b.finish()
