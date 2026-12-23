"""Interchangeable pawn heads. The origin of every head is the centre of the collar socket."""
import math

from mathutils import Matrix, Vector

from meshkit import (METAL, PAINTED, RUNE, WHITE, Builder, ball, band, curve, frame, lathe, loft, mix, on_ball, polar,
                     shell, srgb, tube, tuft)

NECK_RADIUS = 0.115  # the neck of every head must fit inside the collar
GOLD = srgb("#f2b63c")
STEEL = srgb("#aeb8c8")
BLACK = srgb("#171725")


def pose(tilt=13):
    """Transforms for parts around the neck and for the head itself.

    The head is tilted back: the game camera looks from above and has to see the face.
    """
    upright = Matrix.Translation((0, .015, -.055)) @ Matrix.Scale(1.14, 4)
    tilted = upright @ Matrix.Translation((0, 0, .15)) @ Matrix.Rotation(math.radians(-tilt), 4, "X") \
        @ Matrix.Translation((0, 0, -.15))
    return upright, tilted


def neck(b, color):
    b.add(*lathe([(NECK_RADIUS, -.02), (NECK_RADIUS, .04), (.16, .14)], 16), PAINTED, color)


def eye(b, center, radii, x, z, size, iris, roll=0, mirror=True, white=WHITE):
    """Cartoon eye placed on the surface of an ellipsoid head."""
    at, n = on_ball(center, radii, x, z)
    m = frame(at, n, (0, 0, 1)) @ Matrix.Rotation(math.radians(roll), 4, "Z") @ Matrix.Scale(size, 4)
    for pos, rad, tone in (((0, 0, .02), (1.12, 1.2, .25), BLACK), ((0, 0, .08), (.95, 1.03, .28), white),
                           ((-.12, -.08, .24), (.58, .68, .16), iris), ((-.14, -.08, .34), (.30, .40, .10), BLACK),
                           ((.10, .24, .40), (.17, .17, .08), WHITE)):
        v, f = ball(pos, rad, 12, 6)
        b.add([m @ Vector(p) for p in v], f, PAINTED, tone, sharp=80, mirror=mirror)


def fur_ring(b, count, r0, r1, z0, z1, width, thick, tone, offset=0.0, bend=.04):
    """Ring of tufts around the neck. tone: function(index, angle) -> RGB."""
    for i in range(count):
        a = 2 * math.pi * (i + offset) / count
        b.add(*tuft(polar(r0, a, z0), polar(r1, a, z1), width, thick, polar(1, a, .6), bend), PAINTED, tone(i, a), sharp=75)


def head_wolf(mats):
    """The head origin (0,0,0) is the centre of the collar socket."""
    b = Builder("Head_Wolf", mats)
    fur, dark = srgb("#7c8aa6"), srgb("#3b4562")
    light, cream = srgb("#aebbd0"), srgb("#efe8da")
    tooth, black = srgb("#fffaf0"), srgb("#171725")
    b.add(*lathe([(NECK_RADIUS, -.02), (NECK_RADIUS, .04), (.16, .14)], 16), PAINTED, dark)
    upright, tilted = pose()
    b.transform = tilted

    # Skull and muzzle. Colours are assigned to cage faces, so borders stay smooth.
    seg = 18
    rings = [(.235, .29, .09, .08, .08), (.20, .29, .175, .15, .14), (.10, .295, .245, .21, .20),
             (0, .295, .268, .225, .21), (-.09, .285, .250, .205, .19), (-.155, .270, .195, .150, .125),
             (-.205, .258, .142, .096, .075), (-.27, .250, .116, .074, .062), (-.335, .246, .102, .064, .058),
             (-.370, .244, .072, .042, .042)]
    coat = []
    for i in range(len(rings) - 1):
        for s in range(seg):
            if i == 0 or (s == 4 and i < 7):
                coat.append(dark)
            elif (i >= 5 and s in (0, 8)) or (i >= 4 and 9 <= s):
                coat.append(cream)
            else:
                coat.append(light if 9 <= s else fur)
    b.add(*loft(rings, seg, 2.3), PAINTED, coat + [dark, cream], subdiv=1, sharp=70)
    # Lower jaw, mouth interior and fangs.
    b.add(*loft([(-.10, .150, .14, .05, .05), (-.19, .142, .110, .035, .045), (-.27, .140, .084, .026, .038),
                 (-.322, .143, .056, .018, .026)], 12), PAINTED, cream, subdiv=1, sharp=70)
    b.add(*loft([(-.10, .175, .12, .03, .03), (-.21, .175, .092, .03, .03), (-.31, .175, .064, .025, .022)], 10),
          PAINTED, srgb("#5a1626"))
    for x, y, ln in ((.062, -.330, .066), (.090, -.262, .036)):
        b.add(*tuft((x, y, .208), (x * .96, y - .006, .208 - ln), .016, .016, (0, -1, 0)), PAINTED, tooth,
              sharp=75, mirror=True)
    b.add(*tuft((.045, -.305, .155), (.047, -.315, .205), .012, .012, (0, -1, 0)), PAINTED, tooth, sharp=75, mirror=True)
    b.add(*ball((0, -.372, .286), (.056, .036, .038), 12, 6), PAINTED, black, sharp=80)

    # Eyes under heavy brows.
    eye = frame((.121, -.196, .318), (.62, -.78, .22), (0, 0, 1)) @ Matrix.Rotation(math.radians(20), 4, "Z")
    for at, size, tone in (((0, 0, .004), (.066, .048, .016), black), ((0, 0, .010), (.054, .038, .017), srgb("#ffbe1f")),
                           ((-.006, -.002, .022), (.015, .026, .009), black), ((.012, .012, .026), (.008, .008, .006), WHITE)):
        v, f = ball(at, size, 12, 6)
        b.add([eye @ Vector(p) for p in v], f, PAINTED, tone, sharp=80, mirror=True)
    b.add(*tuft((.030, -.258, .334), (.245, -.105, .458), .035, .030, (.3, -1, .5), .022), PAINTED, dark,
          sharp=75, mirror=True)

    # Ears.
    b.add(*tuft((.150, .03, .40), (.262, .045, .735), .118, .050, (.25, -1, 0), -.02), PAINTED,
          lambda c: mix(fur, dark, (c.z - .48) / .16), sharp=75, mirror=True)
    b.add(*tuft((.155, -.012, .43), (.248, .006, .675), .072, .026, (.25, -1, 0), -.014), PAINTED,
          srgb("#c9737f"), sharp=75, mirror=True)

    # Fur: cheeks, a ruff covering the collar, and a mane.
    for root, tip, wd, col in (
            ((.18, .00, .33), (.395, .10, .345), .085, fur), ((.19, -.03, .25), (.405, .06, .195), .090, light),
            ((.16, -.06, .18), (.330, .00, .060), .085, cream)):
        b.add(*tuft(root, tip, wd, .050, (.45, -1, .1), .018), PAINTED, col, sharp=75, mirror=True)
    b.transform = upright
    for layer, (count, r0, r1, z0, z1, wd) in enumerate(((10, .10, .275, .17, .020, .098), (9, .09, .235, .22, .085, .095))):
        for i in range(count):
            a = 2 * math.pi * (i + layer * .5) / count
            front = math.cos(a) > .55
            tone = cream if front else (light if layer == 0 else fur)
            b.add(*tuft(polar(r0, a, z0), polar(r1, a, z1), wd, .045, polar(1, a, .6), .045), PAINTED, tone, sharp=75)
    b.transform = tilted
    for y, z, ty, tz, wd in ((.02, .47, .230, .600, .085), (.09, .43, .345, .500, .095), (.13, .36, .385, .370, .100),
                             (.13, .27, .355, .225, .095)):
        b.add(*tuft((0, y, z), (0, ty, tz), .075, wd * .7, (1, 0, 0)), PAINTED, dark, sharp=75)
        b.add(*tuft((.07, y, z - .03), (.13, ty - .03, tz - .045), .055, wd * .5, (1, 0, 0)), PAINTED,
              mix(fur, dark, .5), sharp=75, mirror=True)
    return b.finish()


def head_jester(mats):
    b = Builder("Head_Jester", mats)
    pink, teal = srgb("#d8307f"), srgb("#18a08f")
    skin, red = srgb("#f7ebe0"), srgb("#c81f3a")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    fur_ring(b, 12, .09, .30, .13, .03, .085, .022, lambda i, a: pink if i % 2 else teal, bend=.02)
    fur_ring(b, 12, .08, .24, .17, .10, .075, .022, lambda i, a: srgb("#fbe9b4"), .5, .02)

    b.transform = tilted
    c, r = (0, 0, .30), (.250, .235, .255)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    # Diamond make-up behind the eyes, a wide grin and a round nose.
    at, n = on_ball(c, r, .098, .335)
    dia = frame(at, n, (0, 0, 1))
    b.add([dia @ Vector(p) for p in ((.052, 0, .004), (0, .125, -.022), (-.052, 0, .004), (0, -.115, -.012), (0, 0, .010))],
          [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], PAINTED, teal, mirror=True, sharp=80)
    eye(b, c, r, .098, .335, .046, srgb("#7a3bd1"))
    b.add(*band(c, r, .172, lambda u: .148 + .105 * u * u, lambda u: .205 + .062 * u * u, .006), PAINTED, red, sharp=80)
    b.add(*band(c, r, .145, lambda u: .168 + .080 * u * u, lambda u: .198 + .052 * u * u, .013), PAINTED, WHITE, sharp=80)
    b.add(*ball((0, -.255, .272), (.050, .048, .048), 14, 8), PAINTED, red, sharp=80)

    # Two-coloured cap with three horns and bells.
    seg, rows = 28, 9
    v, f, rim = shell((0, .012, .315), (.285, .268, .285), 52, seg, rows)
    split = [pink if math.cos(2 * math.pi * (s + .5) / seg) > 0 else teal for _ in range(rows) for s in range(seg)]
    b.add(v, f, PAINTED, split + [teal], sharp=75)
    b.add(*tube(rim, .020, 6, closed=True), METAL, GOLD, sharp=80)
    for path, tone in ((curve((.13, .02, .50), (.40, .02, .86), (.50, -.03, .46), 9), teal),
                       (curve((-.13, .02, .50), (-.40, .02, .86), (-.50, -.03, .46), 9), pink),
                       (curve((0, .06, .52), (0, .10, .98), (0, .42, .72), 9), srgb("#f0b429"))):
        b.add(*tube(path, lambda t: .135 * (1 - t) ** .8 + .022, 10), PAINTED, tone, sharp=75)
        b.add(*ball(path[-1] + Vector((0, 0, -.03)), (.058, .058, .058), 12, 8), METAL, GOLD, sharp=80)
    return b.finish()


def head_wizard(mats):
    b = Builder("Head_Wizard", mats)
    skin, hat, hat_dark = srgb("#eab08a"), srgb("#6a3fc4"), srgb("#3a2280")
    hair, hair2 = srgb("#f3f1ec"), srgb("#cdd3e2")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = tilted
    c, r = (0, 0, .29), (.235, .225, .245)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    eye(b, c, r, .092, .325, .046, srgb("#2d8ae0"))
    b.add(*ball((0, -.262, .262), (.058, .072, .054), 14, 8), PAINTED, srgb("#dd8f6d"), sharp=80)
    b.add(*tuft((.030, -.245, .385), (.205, -.175, .440), .034, .032, (.3, -1, .4), .02), PAINTED, hair, sharp=75, mirror=True)
    # Beard, moustache and hair.
    for x, z, tx, ty, tz, w in ((.19, .22, .27, -.13, -.01, .070), (.13, .17, .175, -.24, -.085, .075)):
        b.add(*tuft((x, -.13, z), (tx, ty, tz), w, .055, (.3, -1, .2), .03), PAINTED, hair2, sharp=75, mirror=True)
    b.add(*tuft((.065, -.18, .18), (.075, -.285, -.13), .075, .055, (0, -1, .2), .03), PAINTED, hair, sharp=75, mirror=True)
    b.add(*tuft((0, -.20, .18), (0, -.315, -.175), .075, .060, (0, -1, .2), .035), PAINTED, hair, sharp=75)
    b.add(*tuft((.012, -.262, .212), (.225, -.215, .150), .044, .036, (.2, -1, .3), .03), PAINTED, WHITE, sharp=75, mirror=True)
    for i in range(7):
        a = math.radians(75 + i * 35)
        b.add(*tuft(polar(.17, a, .33), polar(.275, a, .03), .085, .045, polar(1, a, .3), .03), PAINTED,
              hair if i % 2 else hair2, sharp=75)

    # Pointed hat, bent at the tip and pushed back so the brim does not hide the face.
    seat = Matrix.Translation((0, .035, .420)) @ Matrix.Rotation(math.radians(-15), 4, "X")

    def bend(v):
        out = []
        for x, y, z in v:
            k = max(0, z - .12)
            out.append((x + .55 * k * k, y + .75 * k * k, z - .35 * k * k))
        return out

    v, f = lathe([(.235, -.015), (.385, -.030), (.402, -.012), (.385, .010), (.245, .030), (.222, .10), (.178, .21),
                  (.128, .33), (.080, .45), (.036, .56), (.010, .62)], 26,
                 lambda a, i: (1, .035 * math.sin(2 * a + .6) if 1 <= i <= 3 else 0))
    b.add(bend(v), f, PAINTED, lambda p: mix(hat_dark, hat, .35 + p.z * 2.2), matrix=seat, sharp=70)
    b.add(*lathe([(.236, .030), (.256, .036), (.250, .088), (.222, .094)], 26), METAL, GOLD, matrix=seat)
    b.add(*lathe([(.052, -.01), (.052, .014), (.024, .032)], 6), RUNE, WHITE, sharp=20,
          matrix=seat @ Matrix.Translation((0, -.250, .064)) @ Matrix.Rotation(math.radians(82), 4, "X"))
    # Stars on the hat.
    for a, z, rad, s in ((-.75, .18, .196, .036), (.70, .22, .180, .044), (.05, .30, .146, .032), (2.2, .16, .204, .044),
                         (3.6, .22, .180, .040), (4.4, .13, .216, .034)):
        pts = [(math.sin(k * math.pi / 5) * s * (1 if k % 2 == 0 else .45),
                math.cos(k * math.pi / 5) * s * (1 if k % 2 == 0 else .45), 0) for k in range(10)]
        star = pts + [(0, 0, .012)]
        spot = bend([polar(rad + .004, a, z)])[0]
        m = seat @ frame(spot, polar(1, a, .4), (0, 0, 1))
        b.add(star, [(k, (k + 1) % 10, 10) for k in range(10)], PAINTED, srgb("#ffd75e"), matrix=m, sharp=80)
    return b.finish()


def head_poisoner(mats):
    b = Builder("Head_Poisoner", mats)
    hood, hood_dark = srgb("#4d8a3c"), srgb("#234a2a")
    bone, leather, toxic = srgb("#e6d8b4"), srgb("#5b3a2a"), srgb("#a6f22e")
    neck(b, leather)
    upright, tilted = pose()
    b.transform = upright
    fur_ring(b, 10, .10, .275, .15, .015, .105, .030, lambda i, a: hood_dark if i % 2 else hood)

    b.transform = tilted
    c, r = (0, 0, .30), (.225, .215, .235)
    b.add(*ball(c, r, 20, 10), PAINTED, bone, sharp=80)
    # Beaked mask with a leather seam and a drop of poison.
    b.add(*loft([(-.12, .275, .150, .110, .105), (-.21, .262, .108, .078, .082), (-.31, .238, .074, .056, .056),
                 (-.41, .198, .046, .038, .036), (-.49, .142, .022, .020, .018), (-.515, .112, .007, .008, .008)], 14),
          PAINTED, bone, subdiv=1, sharp=75)
    b.add(*tube([(0, -.185, .350), (0, -.24, .333), (0, -.31, .299), (0, -.41, .241), (0, -.495, .160)], .013, 6),
          PAINTED, leather, sharp=80)
    for y, z, w in ((-.25, .292, .098), (-.34, .262, .070)):
        b.add(*tube([(w * math.cos(t), y, z - .035 + .070 * math.sin(t)) for t in (math.pi * k / 8 for k in range(9))],
                    .011, 5), PAINTED, leather, sharp=80)
    b.add(*tuft((0, -.500, .085), (0, -.505, .165), .026, .026, (0, -1, 0)), PAINTED, toxic, sharp=80)
    b.add(*ball((0, -.500, .082), (.026, .026, .028), 10, 6), PAINTED, toxic, sharp=80)
    # Goggles.
    at, n = on_ball(c, r, .108, .352, -.02)
    m = frame(at, n, (0, 0, 1))
    b.add(*lathe([(.080, 0), (.084, .045), (.070, .056), (.060, .044)], 16), METAL, GOLD, matrix=m, mirror=False)
    b.add(*lathe([(.080, 0), (.084, .045), (.070, .056), (.060, .044)], 16), METAL, GOLD,
          matrix=Matrix.Scale(-1, 4, (1, 0, 0)) @ m)
    for side in (1, -1):
        flip = Matrix.Scale(side, 4, (1, 0, 0))
        b.add(*ball((0, 0, .036), (.062, .062, .026), 14, 6), PAINTED, toxic, matrix=flip @ m, sharp=80)
        b.add(*ball((.020, .022, .060), (.014, .014, .006), 8, 4), PAINTED, WHITE, matrix=flip @ m, sharp=80)

    # Hood with a drooping point.
    def peak(p):
        k = max(0, (p.z - .42) / .2) * max(0, (p.y + .20) / .4)
        return p + Vector((0, .26 * k * k, .17 * k))

    v, f, rim = shell((0, .02, .305), (.292, .278, .305), 50, warp=peak)
    b.add(v, f, PAINTED, lambda p: mix(hood, hood_dark, (p.y + .05) / .5), sharp=75)
    b.add(*tube(rim, .026, 6, closed=True), PAINTED, hood_dark, sharp=80)
    # Vials strapped to the hood.
    for side in (1, -1):
        m = Matrix.Translation((side * .315, -.02, .27)) @ Matrix.Rotation(math.radians(side * -8), 4, "Y")
        b.add(*lathe([(.020, -.085), (.052, -.070), (.058, -.02), (.052, .02), (.024, .045), (.024, .075)], 12),
              PAINTED, lambda p: toxic if p.z < .01 else srgb("#dff3e6"), matrix=m, sharp=60)
        b.add(*lathe([(.030, .070), (.030, .105), (.022, .112)], 10), PAINTED, srgb("#a8743f"), matrix=m)
        b.add(*lathe([(.026, .040), (.034, .046), (.034, .060), (.026, .066)], 10), METAL, GOLD, matrix=m)
    return b.finish()


def head_trapper(mats):
    b = Builder("Head_Trapper", mats)
    skin, beard, beard2 = srgb("#d99b6c"), srgb("#d9601f"), srgb("#a8410f")
    fur, fur2, leather = srgb("#8a5a34"), srgb("#c99a63"), srgb("#5a3723")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = tilted
    c, r = (0, 0, .28), (.245, .228, .240)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.248, .258), (.062, .058, .050), 14, 8), PAINTED, srgb("#c67a50"), sharp=80)
    # One eye and one eye patch.
    eye(b, c, r, .095, .315, .046, srgb("#3f7d3a"), mirror=False)
    at, n = on_ball(c, r, -.095, .315)
    b.add(*ball((0, 0, .008), (.064, .060, .020), 14, 6), PAINTED, BLACK, matrix=frame(at, n, (0, 0, 1)), sharp=80)
    b.add(*tube([on_ball(c, r, x, z, .004)[0] for x, z in ((-.215, .255), (-.16, .29), (-.095, .33), (0, .372), (.09, .405))],
                .011, 5), PAINTED, BLACK, sharp=80)
    b.add(*tuft((.035, -.230, .372), (.200, -.160, .392), .030, .028, (.3, -1, .4), .02), PAINTED, beard2, sharp=75, mirror=True)
    # Wide beard and moustache.
    for x, y, z, tx, ty, tz, w, tone in ((.21, -.04, .22, .335, -.06, .03, .085, beard2), (.16, -.11, .17, .235, -.20, -.055, .085, beard),
                                         (.075, -.16, .15, .10, -.275, -.095, .085, beard2)):
        b.add(*tuft((x, y, z), (tx, ty, tz), w, .060, (.4, -1, .2), .03), PAINTED, tone, sharp=75, mirror=True)
    b.add(*tuft((0, -.17, .16), (0, -.300, -.105), .085, .062, (0, -1, .2), .035), PAINTED, beard, sharp=75)
    b.add(*tuft((.010, -.258, .208), (.245, -.215, .195), .048, .040, (.2, -1, .3), .035), PAINTED, srgb("#f07a2c"), sharp=75, mirror=True)

    # Fur hat with ear flaps.
    v, f = ball((0, .02, .40), (.262, .255, .205), 22, 10)
    b.add(v, f, PAINTED, leather, sharp=80)
    for i in range(14):
        a = 2 * math.pi * i / 14
        b.add(*tuft(polar(.225, a, .415) + Vector((0, .02, 0)), polar(.310, a + .16, .520) + Vector((0, .02, 0)), .085, .045,
                    polar(1, a, 0), .02), PAINTED, fur2 if i % 2 else fur, sharp=75)
    for z, k in ((.32, .110), (.24, .085)):
        b.add(*tuft((.235, .05, z + .09), (.320, .04, z - .13), k, .050, (1, -.3, 0), .02), PAINTED, fur, sharp=75, mirror=True)
    for a in (150, 180, 210):
        a = math.radians(a)
        b.add(*tuft(polar(.20, a, .38), polar(.30, a, .10), .105, .05, polar(1, a, 0), .02), PAINTED, fur, sharp=75)

    # Open steel trap on top of the hat.
    top = Matrix.Translation((0, .03, .590))
    b.add(*lathe([(.075, -.02), (.085, .012), (.060, .028)], 12), METAL, GOLD, matrix=top)
    for side in (1, -1):
        jaw = top @ Matrix.Rotation(math.radians(side * 48), 4, "X")
        arc = [(.225 * math.cos(t), 0, .215 * math.sin(t)) for t in (math.pi * k / 12 for k in range(13))]
        b.add(*tube(arc, .021, 6), METAL, STEEL, matrix=jaw, sharp=80)
        for k in range(1, 8):
            t = math.pi * k / 8
            p = Vector((.225 * math.cos(t), 0, .215 * math.sin(t)))
            tip = p * 1.02 + Vector((0, side * .085, .012))
            b.add(*tuft(p, tip, .026, .020, (0, 0, 1)), METAL, srgb("#e6ecf5"), matrix=jaw, sharp=60)
    b.add(*ball((.225, .03, .590), (.034, .034, .034), 10, 6), METAL, STEEL, sharp=80, mirror=True)
    return b.finish()


def head_assassin(mats):
    b = Builder("Head_Assassin", mats)
    hood, hood_dark = srgb("#4a4a6e"), srgb("#1e1e33")
    scarf, scarf_dark, shade = srgb("#e2d8c2"), srgb("#a8977c"), srgb("#12121f")
    neck(b, scarf_dark)
    upright, tilted = pose()
    b.transform = upright
    # Wrapped scarf with two tails blown back.
    for z, r, w, tone in ((.075, .200, .060, scarf_dark), (.135, .195, .062, scarf)):
        ring = [polar(r, a, z + .018 * math.sin(a * 2 + z * 40)) for a in (2 * math.pi * k / 22 for k in range(22))]
        b.add(*tube(ring, w, 7, closed=True), PAINTED, tone, sharp=75)
    b.add(*tuft((.05, .17, .13), (.27, .47, .09), .085, .024, (.3, .1, 1), .05), PAINTED, scarf, sharp=75)
    b.add(*tuft((-.02, .19, .10), (.07, .49, -.03), .075, .024, (0, .3, 1), .05), PAINTED, scarf_dark, sharp=75)

    b.transform = tilted
    c, r = (0, 0, .30), (.225, .215, .235)
    b.add(*ball(c, r, 20, 10), PAINTED, shade, sharp=80)
    # Mask with a fold over the nose.
    b.add(*band(c, r, .215, lambda u: .105 + .10 * u * u, lambda u: .295 - .035 * abs(u) + .022 * (1 - min(1, abs(u) * 4)), .016,
                18, 4), PAINTED, lambda p: mix(scarf_dark, scarf, (p.z - .12) / .14), solid=.012, sharp=75)
    # Narrow glowing eyes.
    at, n = on_ball(c, r, .092, .345, .006)
    m = frame(at, n, (0, 0, 1)) @ Matrix.Rotation(math.radians(20), 4, "Z")
    eye_shape = [(-.066, -.004, 0), (-.015, -.026, 0), (.045, -.014, 0), (.072, .022, 0), (.010, .014, 0), (0, -.004, .012)]
    b.add([m @ Vector(p) for p in eye_shape], [(k, (k + 1) % 5, 5) for k in range(5)], RUNE, WHITE, sharp=80, mirror=True)

    # Hood with a sharp point leaning forward.
    def peak(p):
        k = max(0, (p.z - .44) / .2) * max(0, 1 - abs(p.x) / .26)
        return p + Vector((0, -.095 * k, .13 * k * k))

    v, f, rim = shell((0, .02, .31), (.300, .285, .312), 50, warp=peak)
    b.add(v, f, PAINTED, lambda p: mix(hood, hood_dark, (p.y + .02) / .45), sharp=75)
    b.add(*tube(rim, .024, 6, closed=True), PAINTED, srgb("#6b6b96"), sharp=80)
    # Crossed daggers behind the head.
    for side in (1, -1):
        m = Matrix.Translation((side * .05, .325, .30)) @ Matrix.Rotation(math.radians(side * 38), 4, "Y")
        b.add([(-.036, 0, -.34), (.036, 0, -.34), (.036, 0, .20), (-.036, 0, .20), (0, .014, .20), (0, -.014, .20),
               (0, .014, -.34), (0, -.014, -.34), (0, 0, -.44)],
              [(0, 6, 4, 3), (6, 1, 2, 4), (1, 7, 5, 2), (7, 0, 3, 5), (0, 8, 6), (6, 8, 1), (1, 8, 7), (7, 8, 0), (3, 4, 2, 5)],
              METAL, STEEL, matrix=m, sharp=20)
        b.add(*tube([(-.085, 0, .21), (0, 0, .195), (.085, 0, .21)], .020, 6), METAL, GOLD, matrix=m, sharp=80)
        b.add(*lathe([(.020, .20), (.024, .27), (.020, .34)], 8), PAINTED, srgb("#5a3723"), matrix=m)
        b.add(*ball((0, 0, .365), (.036, .036, .036), 10, 6), METAL, GOLD, matrix=m, sharp=80)
    return b.finish()


HEADS = {"wolf": head_wolf, "jester": head_jester, "wizard": head_wizard, "poisoner": head_poisoner,
         "trapper": head_trapper, "assassin": head_assassin}
