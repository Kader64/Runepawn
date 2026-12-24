"""Heads of the pawns added after the first eleven, built like those in heads.py."""
import math

from mathutils import Matrix, Vector

from heads import GOLD, STEEL, eye, fur_ring, neck, pose
from meshkit import (METAL, PAINTED, PLAYER, RUNE, WHITE, Builder, ball, band, curve, frame, lathe, loft, mix, on_ball, polar,
                     shell, srgb, tube, tuft)


def head_berserker(mats):
    """A warrior in the pelt of a black bear."""
    b = Builder("Head_Berserker", mats)
    skin, paint = srgb("#e3a57c"), srgb("#c4202f")
    blond, blond2 = srgb("#f0cf74"), srgb("#c9973a")
    pelt, pelt_dark, claw = srgb("#4a3b45"), srgb("#231c28"), srgb("#f6eeda")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    fur_ring(b, 11, .10, .300, .16, .010, .105, .042, lambda i, a: pelt if i % 2 else pelt_dark)

    b.transform = tilted
    c, r = (0, 0, .285), (.236, .222, .238)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.238, .262), (.052, .050, .044), 12, 7), PAINTED, srgb("#cf8560"), sharp=80)
    eye(b, c, r, .094, .322, .046, srgb("#5fb7e8"))
    # War paint: two stripes on each cheek and one across the brow.
    for x0, x1, low in ((.082, .100, .225), (.142, .160, .205)):
        b.add(*tube([on_ball(c, r, x0 + (x1 - x0) * k / 4, .285 - (.285 - low) * k / 4, .002)[0] for k in range(5)], .017, 6),
              PAINTED, paint, sharp=80, mirror=True)
    b.add(*band(c, r, .105, lambda u: .404, lambda u: .440, .004, 12, 2), PAINTED, paint, sharp=80)
    b.add(*tuft((.022, -.236, .345), (.205, -.165, .412), .036, .032, (.3, -1, .5), .018), PAINTED, blond2, sharp=75, mirror=True)
    # Roaring mouth.
    b.add(*band(c, r, .098, lambda u: .118 + .030 * u * u, lambda u: .196 + .014 * u * u, .012, 14, 2), PAINTED, srgb("#4a1220"), sharp=80)
    for x, z, dz in ((-.062, .196, -.030), (-.022, .194, -.024), (.022, .194, -.024), (.062, .196, -.030), (-.045, .126, .024), (.045, .126, .024)):
        p, n = on_ball(c, r, x, z, .018)
        b.add(*tuft(p, p + Vector((0, 0, dz)), .017, .010, n), PAINTED, WHITE, sharp=60)
    # Beard with two braids in golden rings.
    for x, y, z, tx, ty, tz, w, tone in ((.205, -.05, .22, .290, -.09, .06, .070, blond2), (.150, -.13, .13, .190, -.215, -.02, .075, blond),
                                         (.060, -.18, .10, .045, -.250, -.03, .070, blond2)):
        b.add(*tuft((x, y, z), (tx, ty, tz), w, .052, (.4, -1, .2), .03), PAINTED, tone, sharp=75, mirror=True)
    b.add(*tuft((.012, -.250, .212), (.185, -.205, .150), .036, .032, (.2, -1, .3), .030), PAINTED, blond, sharp=75, mirror=True)
    for k in range(4):
        b.add(*ball((.112 + .006 * k, -.232 - .012 * k, .075 - .046 * k), (.036 - .003 * k, .034 - .003 * k, .032), 9, 6), PAINTED,
              blond if k % 2 else blond2, sharp=80, mirror=True)
    b.add(*lathe([(.030, -.014), (.036, 0), (.030, .014)], 10), METAL, GOLD, matrix=Matrix.Translation((.133, -.274, -.104)), mirror=False)
    b.add(*lathe([(.030, -.014), (.036, 0), (.030, .014)], 10), METAL, GOLD, matrix=Matrix.Translation((-.133, -.274, -.104)))
    b.add(*tuft((.133, -.274, -.106), (.138, -.284, -.165), .026, .024, (0, -1, 0)), PAINTED, blond, sharp=75, mirror=True)

    # The bear: hood, snout above the brow, ears, eyes and teeth.
    v, f, rim = shell((0, .035, .325), (.290, .270, .285), 62)
    b.add(v, f, PAINTED, lambda p: mix(pelt, pelt_dark, (p.y + .02) / .35), sharp=75)
    b.add(*loft([(-.05, .560, .150, .085, .070), (-.15, .545, .125, .070, .055), (-.235, .522, .095, .050, .045), (-.290, .508, .060, .034, .030)],
                14), PAINTED, lambda p: mix(pelt, srgb("#80695f"), (-.10 - p.y) / .18), subdiv=1, sharp=75)
    b.add(*ball((0, -.292, .530), (.040, .026, .026), 10, 6), PAINTED, srgb("#15101a"), sharp=80)
    b.add(*ball((.088, -.135, .602), (.022, .018, .022), 8, 5), PAINTED, paint, sharp=80, mirror=True)
    b.add(*lathe([(.088, 0), (.092, .024), (.070, .050), (.030, .058)], 14), PAINTED, pelt, sharp=80, mirror=False,
          matrix=Matrix.Translation((.185, .03, .590)) @ Matrix.Rotation(math.radians(38), 4, "Y") @ Matrix.Rotation(math.radians(62), 4, "X"))
    b.add(*lathe([(.088, 0), (.092, .024), (.070, .050), (.030, .058)], 14), PAINTED, pelt, sharp=80,
          matrix=Matrix.Translation((-.185, .03, .590)) @ Matrix.Rotation(math.radians(-38), 4, "Y") @ Matrix.Rotation(math.radians(62), 4, "X"))
    for x, y in ((.052, -.268), (.092, -.205), (.118, -.140)):
        b.add(*tuft((x, y, .500), (x * 1.05, y - .012, .425), .022, .020, (0, -1, 0)), PAINTED, claw, sharp=50, mirror=True)
    for i in range(12):
        a = math.radians(48 + i * 24)
        b.add(*tuft(polar(.235, a, .34 + .06 * (i % 2)) + Vector((0, .03, 0)), polar(.350, a + .08, .20 + .08 * (i % 2)) + Vector((0, .03, 0)), .095, .045,
                    polar(1, a, .3), .03), PAINTED, pelt if i % 2 else pelt_dark, sharp=75)
    # War axe on the back.
    m = Matrix.Translation((.05, .335, .40)) @ Matrix.Rotation(math.radians(28), 4, "Y")
    b.add(*tube([(0, 0, -.42), (0, 0, .40)], .022, 6), PAINTED, srgb("#6b4428"), matrix=m, sharp=80)
    outline = [(.02, .10), (.075, .085), (.205, -.01), (.235, .165), (.205, .345), (.075, .245), (.02, .23)]
    for side in (1, -1):
        n = len(outline)
        ring = [(side * x, y, z) for y in (-.022, .022) for x, z in outline]
        b.add(ring, [tuple(range(n)), tuple(range(n, 2 * n))] + [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)], METAL,
              lambda p: mix(srgb("#8792a8"), srgb("#eef2f8"), (abs(p.x) - .11) / .09), matrix=m, bevel=.008, sharp=30)
    b.add(*lathe([(.034, .09), (.040, .11), (.040, .22), (.034, .24)], 8), METAL, GOLD, matrix=m)
    return b.finish()


def head_snowman(mats):
    b = Builder("Head_Snowman", mats)
    snow, shade, ice = srgb("#ffffff"), srgb("#bcd6f2"), srgb("#8fdcff")
    coal, carrot, felt, felt_light = srgb("#20222f"), srgb("#ff8a1f"), srgb("#33405f"), srgb("#4b5b82")
    neck(b, shade)
    upright, tilted = pose()
    b.transform = upright
    # Knitted scarf in the player's colour with one loose end.
    for z, r, w, k in ((.070, .205, .062, 1), (.135, .198, .058, .82)):
        ring = [polar(r, a, z + .010 * math.sin(a * 3 + z * 30)) for a in (2 * math.pi * i / 24 for i in range(24))]
        b.add(*tube(ring, w, 8, closed=True), PLAYER, (k,) * 3, sharp=75)
    end = curve((.135, -.200, .115), (.200, -.275, .070), (.185, -.285, -.090), 6)
    b.add(*tube(end, lambda t: .046 + .012 * t, 6), PLAYER, (.92,) * 3, sharp=60)
    for k in range(3):
        b.add(*tuft((.150 + .035 * k, -.285, -.085), (.145 + .040 * k, -.290, -.150), .015, .014, (0, -1, 0)), PLAYER, (.75,) * 3, sharp=75)

    b.transform = tilted
    c, r = (0, 0, .315), (.255, .242, .240)
    b.add(*ball(c, r, 24, 13), PAINTED, lambda p: mix(shade, snow, (p.z - .10) / .20), sharp=80)
    # Coal eyes under cheeky brows, a carrot and a crooked smile of coal.
    for side, size in ((1, 1.0), (-1, .92)):
        at, n = on_ball(c, r, side * .094, .368)
        m = frame(at, n, (0, 0, 1)) @ Matrix.Scale(size, 4)
        b.add(*ball((0, 0, .008), (.045, .052, .026), 9, 5), PAINTED, coal, matrix=m, sharp=30)
        b.add(*ball((.014, .018, .034), (.012, .012, .007), 7, 4), PAINTED, WHITE, matrix=m, sharp=80)
    b.add(*tuft((.045, -.235, .445), (.180, -.180, .462), .018, .016, (.3, -1, .4), .016), PAINTED, coal, sharp=75)
    b.add(*tuft((-.045, -.238, .428), (-.180, -.178, .478), .018, .016, (-.3, -1, .4), .016), PAINTED, coal, sharp=75)
    b.add(*loft([(-.200, .310, .052, .050, .050), (-.290, .306, .042, .040, .040), (-.390, .306, .026, .025, .025), (-.475, .312, .007, .007, .007)], 10),
          PAINTED, lambda p: mix(carrot, srgb("#ffb04a"), (-.36 - p.y) / .12), sharp=60)
    for y, w in ((-.300, .042), (-.365, .032)):
        b.add(*tube([(w * math.cos(t), y, .306 + w * math.sin(t)) for t in (math.radians(20 + 14 * k) for k in range(8))], .0045, 4), PAINTED,
              srgb("#c95c10"), sharp=80)
    for k in range(6):
        u = k / 2.5 - 1
        at, n = on_ball(c, r, .135 * u + .008, .200 + .052 * u * u + .010 * u)
        b.add(*ball((0, 0, .006), (.021, .019, .014), 7, 4), PAINTED, coal, matrix=frame(at, n, (0, 0, 1)), sharp=30)
    for x in (.172, -.172):
        at, n = on_ball(c, r, x, .268, .002)
        b.add(*ball((0, 0, 0), (.036, .026, .005), 10, 4), PAINTED, srgb("#ffc9d4"), matrix=frame(at, n, (0, 0, 1)), sharp=80)
    # Dented top hat, askew, with snow on the brim and an ice crystal in its band.
    seat = Matrix.Translation((.030, .030, .500)) @ Matrix.Rotation(math.radians(11), 4, "Y") @ Matrix.Rotation(math.radians(-5), 4, "X")
    b.add(*lathe([(.150, -.012), (.322, -.022), (.338, -.004), (.322, .014), (.205, .022), (.196, .10), (.202, .24), (.222, .315), (.206, .335), (.10, .318), (.01, .312)],
                 26, lambda a, i: (1, .020 * math.sin(2 * a + .4) if 1 <= i <= 3 else .016 * math.sin(a * 2) if i >= 7 else 0)), PAINTED,
          lambda p: mix(felt, felt_light, p.z / .30), matrix=seat, sharp=50)
    b.add(*lathe([(.202, .026), (.214, .032), (.212, .082), (.200, .088)], 26), PAINTED, ice, matrix=seat, sharp=60)
    b.add(*lathe([(.050, -.01), (.050, .016), (.020, .036)], 6), RUNE, WHITE, sharp=20,
          matrix=seat @ Matrix.Translation((0, -.210, .058)) @ Matrix.Rotation(math.radians(86), 4, "X"))
    for a, rad, sx, sz in ((2.0, .262, .085, .034), (2.6, .258, .070, .028), (-1.25, .268, .080, .032), (-1.8, .262, .062, .026)):
        b.add(*ball(polar(rad, a, .020), (sx, sx * .72, sz), 10, 6), PAINTED, snow, matrix=seat, sharp=80)
    b.add(*ball((.02, .02, .326), (.165, .160, .034), 14, 6), PAINTED, snow, matrix=seat, sharp=80)
    # Icicles under the brim at the back and sides.
    for a, drop in ((1.45, .13), (1.75, .09), (-1.45, .11), (-1.72, .15), (2.6, .12), (3.1, .16), (3.6, .11)):
        root = seat @ Vector(polar(.300, a, -.008))
        b.add(*tuft(root, root + Vector((0, 0, -drop)), .026, .026, polar(1, a, 0)), PAINTED, ice, sharp=40)
    return b.finish()


def head_phoenix(mats):
    b = Builder("Head_Phoenix", mats)
    red, crimson, plum = srgb("#e8362c"), srgb("#a81438"), srgb("#5c1144")
    orange, gold, pale = srgb("#ff8420"), srgb("#ffc43a"), srgb("#fff0b0")
    neck(b, crimson)
    upright, tilted = pose()
    b.transform = upright
    # Feather collar, three layers from plum to gold.
    fur_ring(b, 12, .10, .310, .135, -.020, .080, .026, lambda i, a: plum, bend=.03)
    fur_ring(b, 12, .10, .268, .165, .035, .078, .026, lambda i, a: crimson, .5, .03)
    fur_ring(b, 10, .09, .222, .185, .090, .074, .026, lambda i, a: gold if i % 2 else orange, bend=.03)

    b.transform = tilted
    c, r = (0, 0, .315), (.222, .222, .228)
    b.add(*ball(c, r, 22, 12), PAINTED, lambda p: mix(crimson, red, (p.z - .14) / .20), sharp=80)
    # Pale feathers around the eyes.
    for a, tx, tz, w, tone in ((0, .262, .455, .052, gold), (1, .290, .375, .052, orange), (2, .272, .292, .050, gold), (3, .225, .222, .046, orange)):
        b.add(*tuft((.075, -.200, .335), (tx, -.055, tz), w, .020, (.5, -1, .1), .040), PAINTED, tone, sharp=75, mirror=True)
    eye(b, c, r, .100, .350, .054, srgb("#ff9a1a"), roll=14)
    b.add(*tuft((.018, -.240, .385), (.225, -.140, .470), .036, .030, (.3, -1, .5), .022), PAINTED, plum, sharp=75, mirror=True)
    # Hooked beak, slightly open.
    b.add(*loft([(-.150, .302, .092, .064, .040), (-.230, .300, .078, .054, .032), (-.310, .284, .054, .040, .030), (-.375, .250, .030, .028, .032),
                 (-.402, .205, .008, .014, .018)], 14), METAL, lambda p: mix(gold, srgb("#e08a18"), (-.27 - p.y) / .12), subdiv=1, sharp=75)
    b.add(*loft([(-.150, .232, .072, .026, .034), (-.235, .226, .054, .020, .028), (-.300, .218, .024, .012, .016)], 12), METAL, srgb("#d98216"),
          subdiv=1, sharp=75)
    b.add(*ball((.040, -.300, .312), (.010, .012, .008), 6, 4), PAINTED, plum, sharp=80, mirror=True)
    # Feathers of the head and neck, blown backwards.
    for row, (z, tz, r1, n) in enumerate(((.42, .47, .345, 7), (.32, .31, .365, 7), (.22, .15, .345, 7))):
        for i in range(n):
            a = math.radians(84 + i * 32)
            b.add(*tuft(polar(.185, a, z), polar(r1, a, tz), .080, .034, polar(1, a, .4), .030), PAINTED,
                  (red, crimson, plum)[(row + i % 2) % 3], sharp=75)
    # Crest of flame feathers with eyes at their tips.
    for x, ty, tz, w, tone, tip in ((0, .100, .930, .078, gold, pale), (.085, .150, .850, .072, orange, gold), (.170, .200, .735, .066, red, orange),
                                    (.225, .240, .600, .058, crimson, red)):
        for side in ((1, -1) if x else (1,)):
            root, end = Vector((side * x * .45, -.03 + x * .3, .505 - x * .3)), Vector((side * x * 1.25, ty, tz))
            b.add(*tuft(root, end, w, .024, (0, -1, .35), -.060), PAINTED, lambda p, z0=root.z, z1=end.z, a=tone, q=tip:
                  mix(a, q, (p.z - z0 - .35 * (z1 - z0)) / (.5 * (z1 - z0))), sharp=75)
    for x, ty, tz, w in ((.045, .250, .800, .062), (.130, .310, .670, .060), (.190, .330, .530, .056)):
        b.add(*tuft((x * .4, .080, .500), (x * 1.3, ty, tz), w, .024, (0, 1, .5), .045), PAINTED, lambda p: mix(crimson, orange, (p.z - .50) / .22),
              sharp=75, mirror=True)
    # Ember on the brow.
    at, n = on_ball(c, r, 0, .455, .004)
    b.add(*lathe([(.036, -.01), (.036, .012), (.014, .028)], 6), RUNE, WHITE, sharp=20, matrix=frame(at, n, (0, 0, 1)))
    return b.finish()


# Colours of the three potions, as in the effects: speed, shield, renewal.
POTIONS = ("#ffffff", "#4db8ff", "#a35bff")


def head_alchemist(mats):
    b = Builder("Head_Alchemist", mats)
    skin, hair, hair2 = srgb("#efc3a0"), srgb("#c3a6ee"), srgb("#8f6cc9")
    cap, cap_dark, glass, cork = srgb("#8f3f4e"), srgb("#4a1c30"), srgb("#b9d3e0"), srgb("#a8743f")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    # High leather collar with brass buttons.
    v, f = lathe([(.150, .160), (.255, .135), (.285, .050), (.262, -.010), (.225, .000)], 24, lambda a, i: (1, -.055 * max(0, math.cos(a)) if i < 2 else 0))
    b.add(v, f[:-2], PAINTED, lambda p: mix(cap_dark, cap, (p.z + .01) / .15), solid=.020, sharp=60)
    for a in (-.32, .32):
        b.add(*ball(polar(.285, a, .040), (.022, .022, .022), 9, 5), METAL, GOLD, sharp=80)

    b.transform = tilted
    c, r = (0, 0, .300), (.226, .216, .245)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.248, .268), (.040, .062, .042), 12, 7), PAINTED, srgb("#e39c80"), sharp=80)
    # Round glasses, one lens larger than the other.
    for side, size in ((1, 1.0), (-1, .82)):
        at, n = on_ball(c, r, side * .100, .338, .012)
        m = frame(at, Vector((n.x * .55, n.y, n.z)), (0, 0, 1)) @ Matrix.Scale(size, 4)
        b.add(*ball((0, 0, 0), (.080, .080, .018), 16, 6), PAINTED, WHITE, matrix=m, sharp=80)
        b.add(*ball((side * -.012, -.006, .016), (.034, .036, .008), 10, 5), PAINTED, srgb("#2f9f6b"), matrix=m, sharp=80)
        b.add(*ball((side * -.014, -.006, .022), (.017, .019, .007), 8, 4), PAINTED, srgb("#171725"), matrix=m, sharp=80)
        b.add(*ball((.020, .026, .022), (.012, .012, .006), 7, 4), PAINTED, WHITE, matrix=m, sharp=80)
        b.add(*tube([(.088 * math.cos(t), .088 * math.sin(t), .012) for t in (2 * math.pi * k / 20 for k in range(20))], .015, 6, closed=True), METAL, GOLD,
              matrix=m, sharp=80)
    b.add(*tube(curve((-.028, -.222, .345), (0, -.262, .362), (.022, -.226, .345), 4), .010, 5), METAL, GOLD, sharp=80)
    b.add(*tuft((.035, -.215, .432), (.195, -.150, .462), .026, .024, (.3, -1, .4), .022), PAINTED, hair2, sharp=75)
    b.add(*tuft((-.035, -.215, .418), (-.190, -.150, .480), .026, .024, (-.3, -1, .4), .022), PAINTED, hair2, sharp=75)
    # Curled moustache, a pointed beard and a grin.
    b.add(*tube(curve((.008, -.252, .212), (.130, -.300, .160), (.225, -.215, .262), 9), lambda t: .036 * (1 - t) ** .7 + .006, 7), PAINTED,
          lambda p: mix(hair, hair2, (abs(p.x) - .06) / .15), sharp=80, mirror=True)
    b.add(*band(c, r, .066, lambda u: .132 + .024 * u * u, lambda u: .170, .006, 12, 2), PAINTED, WHITE, sharp=80)
    b.add(*tuft((0, -.180, .108), (0, -.275, -.045), .052, .042, (0, -1, .2), .020), PAINTED, hair, sharp=75)
    # Wild hair on both sides.
    for i in range(12):
        a = math.radians(70 + i * 20)
        wild = .03 * math.sin(i * 2.3)
        b.add(*tuft(polar(.185, a, .30), polar(.385 + wild, a, .40 + .10 * math.sin(i * 1.7)), .095, .050, polar(1, a, .3), .03), PAINTED,
              hair if i % 2 else hair2, sharp=75)
        b.add(*tuft(polar(.180, a, .22), polar(.335 - wild, a + .1, .16), .085, .045, polar(1, a, .3), .03), PAINTED, hair2 if i % 2 else hair, sharp=75)
    # Cap with a brass band which holds three potions.
    v, f = ball((0, .025, .455), (.225, .215, .130), 22, 8)
    b.add(v, f, PAINTED, lambda p: mix(cap_dark, cap, (p.z - .42) / .10), sharp=80)
    b.add(*tube([polar(.222, 2 * math.pi * k / 26, .462) + Vector((0, .025, 0)) for k in range(26)], .024, 6, closed=True), METAL, GOLD, sharp=80)
    for x, y, lean, size, code in ((0, -.045, 0, 1.12, POTIONS[1]), (.150, .030, 26, .92, POTIONS[0]), (-.150, .030, -26, .92, POTIONS[2])):
        liquid = srgb(code)
        m = Matrix.Translation((x, y, .570)) @ Matrix.Rotation(math.radians(lean), 4, "Y") @ Matrix.Scale(size, 4)
        b.add(*lathe([(.030, -.030), (.082, -.004), (.108, .055), (.100, .108), (.062, .150), (.034, .172), (.034, .226)], 16), PAINTED,
              lambda p, q=liquid: q if p.z < .130 else glass, matrix=m, sharp=70)
        b.add(*tube([(.036 * math.cos(t), .036 * math.sin(t), .222) for t in (2 * math.pi * k / 12 for k in range(12))], .010, 5, closed=True), METAL, GOLD,
              matrix=m, sharp=80)
        b.add(*lathe([(.028, .215), (.034, .262), (.020, .270)], 10), PAINTED, cork, matrix=m, sharp=50)
        for bx, bz, s in ((.030, .070, .014), (-.022, .046, .010), (.004, .096, .009)):
            b.add(*ball((bx, -.100 + abs(bx) * .3, bz), (s, s * .6, s), 7, 4), PAINTED, mix(liquid, WHITE, .65), matrix=m, sharp=80)
    return b.finish()


MORE_HEADS = {"berserker": head_berserker, "snowman": head_snowman, "phoenix": head_phoenix, "alchemist": head_alchemist}
