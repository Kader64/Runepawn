"""Heads of the Pirate Crew, built like those in heads.py. The Trapper joined the crew with the head he already had."""
import math

from mathutils import Matrix, Vector

from heads import BLACK, GOLD, STEEL, eye, neck, pose
from meshkit import METAL, PAINTED, WHITE, Builder, ball, band, curve, frame, lathe, loft, mix, on_ball, polar, shell, srgb, tube, tuft


def head_cannoneer(mats):
    """A gunner with soot on her face who carries a small bronze cannon on her head scarf."""
    b = Builder("Head_Cannoneer", mats)
    skin, hair, hair2 = srgb("#a9683f"), srgb("#2a1d2c"), srgb("#4a3040")
    scarf, scarf_dark, soot = srgb("#d8323c"), srgb("#8c1a2c"), srgb("#4a3438")
    bronze, bronze_dark, wood, wood_dark = srgb("#e0923a"), srgb("#8a4f1f"), srgb("#8a5630"), srgb("#553220")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    # A neckerchief with its knot at the front.
    ring = [polar(.200, a, .080 - .030 * math.cos(a)) for a in (2 * math.pi * k / 24 for k in range(24))]
    b.add(*tube(ring, .058, 8, closed=True), PAINTED, WHITE, sharp=75)
    b.add(*tuft((.010, -.250, .050), (.085, -.300, -.075), .050, .026, (0, -1, .2), .015), PAINTED, WHITE, sharp=75, mirror=True)
    b.add(*ball((0, -.262, .050), (.040, .034, .036), 10, 6), PAINTED, srgb("#d9dfec"), sharp=80)

    b.transform = tilted
    c, r = (0, 0, .285), (.232, .220, .238)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.238, .262), (.040, .044, .040), 12, 7), PAINTED, srgb("#91532f"), sharp=80)
    eye(b, c, r, .094, .322, .050, srgb("#f0a83f"))
    b.add(*tuft((.030, -.234, .392), (.200, -.165, .432), .030, .026, (.3, -1, .5), .016), PAINTED, hair, sharp=75, mirror=True)
    # A wide grin and soot from the powder on one cheek.
    b.add(*band(c, r, .092, lambda u: .150 + .044 * u * u, lambda u: .196 + .012 * u * u, .006, 14, 2), PAINTED, srgb("#4a1220"), sharp=80)
    b.add(*band(c, r, .076, lambda u: .172 + .026 * u * u, lambda u: .193 + .012 * u * u, .011, 14, 2), PAINTED, WHITE, sharp=80)
    at, n = on_ball(c, r, -.158, .238, .002)
    b.add(*ball((0, 0, 0), (.044, .026, .006), 10, 4), PAINTED, soot, matrix=frame(at, n, (.35, 0, 1)), sharp=80)
    # Hair under the scarf, in two thick plaits.
    for i in range(5):
        a = math.radians(120 + i * 30)
        b.add(*tuft(polar(.195, a, .330), polar(.285, a, .050), .115, .050, polar(1, a, .3), .03), PAINTED, hair2 if i % 2 else hair, sharp=75)
    for k in range(5):
        b.add(*ball((.236 + .008 * k, -.055 - .016 * k, .215 - .062 * k), (.050 - .004 * k, .046 - .004 * k, .042), 9, 6), PAINTED,
              hair if k % 2 else hair2, sharp=80, mirror=True)
    b.add(*tuft((.272, -.124, -.060), (.285, -.140, -.140), .036, .032, (0, -1, 0)), PAINTED, hair, sharp=75, mirror=True)
    b.add(*tube([(.222 + .034 * math.cos(t), -.088, .205 + .036 * math.sin(t)) for t in (2 * math.pi * k / 12 for k in range(12))], .010, 5, closed=True),
          METAL, GOLD, sharp=80, mirror=True)

    # Head scarf with light spots, tied at the back.
    v, f, rim = shell((0, .022, .345), (.258, .248, .232), 66)
    b.add(v, f, PAINTED, lambda p: mix(scarf_dark, scarf, (p.z - .30) / .16), sharp=75)
    b.add(*tube([p for p in rim if p.z > .30], .024, 6), PAINTED, scarf, sharp=75)
    b.add(*tuft((.02, .245, .330), (.130, .390, .200), .070, .026, (.3, 1, .4), .04), PAINTED, scarf, sharp=75)
    b.add(*tuft((-.02, .245, .320), (-.060, .380, .110), .064, .026, (-.2, 1, .4), .04), PAINTED, scarf_dark, sharp=75)

    # The cannon on its carriage looks ahead over her brow.
    m = Matrix.Translation((0, .010, .660)) @ Matrix.Rotation(math.radians(-7), 4, "X")
    b.add(*loft([(.190, -.075, .092, .040, .050), (-.150, -.075, .092, .040, .050)], 12, 6), PAINTED, wood, matrix=m, sharp=50)
    for y in (.120, -.095):
        wheel = m @ Matrix.Translation((.112, y, -.082)) @ Matrix.Rotation(math.radians(90), 4, "Y")
        b.add(*lathe([(.056, -.020), (.064, -.012), (.064, .012), (.056, .020)], 14), PAINTED, wood_dark, matrix=wheel, sharp=50, mirror=False)
        other = m @ Matrix.Translation((-.112, y, -.082)) @ Matrix.Rotation(math.radians(90), 4, "Y")
        b.add(*lathe([(.056, -.020), (.064, -.012), (.064, .012), (.056, .020)], 14), PAINTED, wood_dark, matrix=other, sharp=50)
        for at in (wheel, other):
            b.add(*lathe([(.022, -.028), (.022, .028)], 8), METAL, GOLD, matrix=at, sharp=50)
    barrel = m @ Matrix.Translation((0, 0, .030)) @ Matrix.Rotation(math.radians(90), 4, "X")  # the lathe now runs towards the front
    b.add(*lathe([(.020, -.265), (.036, -.250), (.030, -.228), (.070, -.215), (.100, -.180), (.102, -.080), (.090, .060), (.078, .230), (.098, .262), (.108, .292),
                  (.100, .318), (.070, .322)], 20), METAL, lambda p: mix(bronze_dark, bronze, (p.z + .30) / .25), matrix=barrel, sharp=60)
    b.add(*lathe([(.071, .318), (.071, .326)], 18), PAINTED, BLACK, matrix=barrel, sharp=60)
    for z, size in ((-.130, .108), (.070, .096)):
        b.add(*lathe([(size - .008, z - .020), (size, z - .010), (size, z + .010), (size - .008, z + .020)], 20), METAL, GOLD, matrix=barrel, sharp=60)
    # A lit fuse.
    fuse = curve((0, .165, .128), (.010, .180, .200), (.050, .205, .222), 5)
    b.add(*tube(fuse, .011, 5), PAINTED, srgb("#f3e8cf"), matrix=m, sharp=80)
    b.add(*ball((.054, .207, .228), (.032, .032, .036), 8, 6), PAINTED, srgb("#ffd34a"), matrix=m, sharp=30)
    return b.finish()


def head_boatswain(mats):
    """An old sailor in a cocked hat, with a coil of rope on his shoulders and a large hook over them."""
    b = Builder("Head_Boatswain", mats)
    skin, beard, beard2 = srgb("#e8ab82"), srgb("#eef1f6"), srgb("#aab4c8")
    hat, hat_dark, rope, rope_dark = srgb("#2c4a78"), srgb("#182a4c"), srgb("#e0bd7c"), srgb("#a87d42")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    # The coil. The light and dark strands run around it.
    for z, size in ((.045, .232), (.112, .218)):
        ring = [polar(size, a, z) for a in (2 * math.pi * k / 40 for k in range(40))]
        v, f = tube(ring, .044, 8, closed=True)
        b.add(v, f, PAINTED, [rope_dark if (i // 8 + i % 8) % 8 < 2 else rope for i in range(len(f))], sharp=75)

    b.transform = tilted
    c, r = (0, 0, .285), (.234, .222, .238)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.248, .268), (.056, .058, .050), 14, 8), PAINTED, srgb("#d9825f"), sharp=80)
    eye(b, c, r, .094, .328, .046, srgb("#2f8fd0"))
    b.add(*tuft((.026, -.240, .378), (.210, -.160, .410), .044, .036, (.3, -1, .4), .022), PAINTED, beard, sharp=75, mirror=True)
    # Side whiskers, a short square beard and a moustache.
    for x, y, z, tx, ty, tz, w, tone in ((.222, -.030, .300, .290, -.075, .110, .080, beard2), (.200, -.085, .200, .250, -.170, .015, .085, beard),
                                         (.120, -.150, .150, .150, -.250, -.020, .085, beard2), (.045, -.180, .140, .050, -.285, -.040, .080, beard)):
        b.add(*tuft((x, y, z), (tx, ty, tz), w, .055, (.4, -1, .2), .030), PAINTED, tone, sharp=75, mirror=True)
    b.add(*tuft((.008, -.262, .218), (.200, -.215, .150), .050, .042, (.2, -1, .3), .034), PAINTED, WHITE, sharp=75, mirror=True)
    for i in range(5):
        a = math.radians(120 + i * 30)
        b.add(*tuft(polar(.195, a, .340), polar(.275, a, .130), .110, .048, polar(1, a, .3), .03), PAINTED, beard2 if i % 2 else beard, sharp=75)

    # Cocked hat: a crown, and a brim that is turned up on three sides, with a gold edge.
    b.add(*ball((0, .025, .465), (.232, .226, .165), 22, 10), PAINTED, hat, sharp=80)
    count, low, high = 48, [], []
    for k in range(count):
        a = 2 * math.pi * k / count
        # The corners point forward and to both sides at the back.
        corner = .5 + .5 * math.cos(3 * a)
        low.append(polar(.228, a, .432) + Vector((0, .025, 0)))
        high.append(polar(.270 + .125 * corner ** 1.5, a, .590 - .115 * corner) + Vector((0, .025, 0)))
    faces = [(k, (k + 1) % count, count + (k + 1) % count, count + k) for k in range(count)]
    b.add(low + high, faces, PAINTED, lambda p: mix(hat_dark, hat, (p.z - .43) / .12), solid=.024, sharp=60)
    b.add(*tube(high, .017, 6, closed=True), METAL, GOLD, sharp=80)
    # An anchor on the front of the hat would be too small on a phone, a gold button is not.
    b.add(*lathe([(.046, -.010), (.046, .010), (.026, .024)], 14), METAL, GOLD, matrix=frame((.150, -.150, .560), (.62, -.70, .35), (0, 0, 1)), sharp=60)

    # The hook stands on his back, with its point to the side.
    m = Matrix.Translation((-.040, .315, .300)) @ Matrix.Rotation(math.radians(-10), 4, "Y")
    b.add(*tube([(0, 0, -.300), (0, 0, .230)], .030, 8), PAINTED, srgb("#7a4a2a"), matrix=m, sharp=80)
    b.add(*lathe([(.040, .190), (.054, .205), (.054, .260), (.036, .280)], 12), METAL, GOLD, matrix=m, sharp=60)
    path = [Vector((0, 0, .260)), Vector((0, 0, .400))] + [
        Vector((.150 - .150 * math.cos(t), 0, .440 + .165 * math.sin(t))) for t in (math.radians(215) * k / 12 for k in range(13))]
    b.add(*tube(path, lambda t: .040 if t < .75 else .040 * (1 - (t - .75) / .25) ** .8 + .003, 9), METAL, lambda p: mix(STEEL, srgb("#eef2f8"), (p.z - .30) / .30),
          matrix=m, sharp=80)
    b.add(*tuft((.300, 0, .425), (.205, 0, .405), .030, .024, (0, -1, 0)), METAL, srgb("#eef2f8"), matrix=m, sharp=60)
    return b.finish()


def _bicorne(b, hat, dark, z=.455, half=.39, height=.275):
    """A wide hat turned up at the front and the back, with a gold edge and one large button."""
    b.add(*ball((0, .03, z), (.236, .226, .15), 18, 9), PAINTED, dark, sharp=80)
    steps, rows = 18, 2
    for side in (-1, 1):
        points = []
        for j in range(rows + 1):
            for k in range(steps + 1):
                u, t = 2 * k / steps - 1, j / rows
                droop = .055 * u * u
                low, high = z + .020 - droop, z + .030 + height * (1 - abs(u) ** 2.6) ** .75 - droop
                y = .03 + side * (.225 * math.sqrt(max(0, 1 - abs(u) ** 2.2)) + .020 - .075 * t * (1 - u * u))
                points.append((half * u, y, low + (high - low) * t))
        row = steps + 1
        faces = [(j * row + k, j * row + k + 1, (j + 1) * row + k + 1, (j + 1) * row + k) for j in range(rows) for k in range(steps)]
        b.add(points, faces, PAINTED, lambda p: mix(dark, hat, (p.z - z) / .16), solid=.030, sharp=70)
        b.add(*tube(points[-row:], .021, 6), METAL, GOLD, sharp=80)
    b.add(*lathe([(.066, -.012), (.066, .012), (.036, .030)], 14), METAL, GOLD, matrix=frame((0, -.215, z + .150), (0, -1, .30), (0, 0, 1)), sharp=60)


def head_captain(mats):
    """The captain gives orders from under a wide hat with a white feather, which keeps him apart from the Boatswain."""
    b = Builder("Head_Captain", mats)
    skin, beard, beard2 = srgb("#dc9a6e"), srgb("#2a2230"), srgb("#4a3d52")
    coat, coat_dark = srgb("#c8283c"), srgb("#7c1530")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    v, f = lathe([(.150, .150), (.262, .165), (.300, .070), (.272, -.010), (.225, .000)], 20, lambda a, i: (1, -.090 * max(0, math.cos(a)) if i < 2 else 0))
    b.add(v, f[:-2], PAINTED, lambda p: mix(coat_dark, coat, (p.z + .01) / .15), solid=.022, sharp=60)
    b.add(*tube([polar(.304, 2 * math.pi * k / 24, .060) for k in range(24)], .020, 6, closed=True), METAL, GOLD, sharp=80)

    b.transform = tilted
    c, r = (0, 0, .285), (.236, .224, .240)
    b.add(*ball(c, r, 18, 10), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.250, .262), (.054, .060, .050), 10, 6), PAINTED, srgb("#c9764f"), sharp=80)
    eye(b, c, r, .096, .330, .052, srgb("#3f9a4c"))
    b.add(*tuft((.024, -.242, .388), (.215, -.160, .428), .046, .036, (.3, -1, .4), .020), PAINTED, beard, sharp=75, mirror=True)
    # A black beard in five large locks and a moustache with raised ends.
    for root, tip, w, tone in (((.215, -.040, .270), (.285, -.090, .040), .105, beard2), ((.120, -.140, .170), (.165, -.250, -.060), .115, beard)):
        b.add(*tuft(root, tip, w, .060, (.4, -1, .2), .030), PAINTED, tone, sharp=75, mirror=True)
    b.add(*tuft((0, -.175, .150), (0, -.300, -.120), .105, .065, (0, -1, .2), .035), PAINTED, beard2, sharp=75)
    b.add(*tube(curve((.012, -.268, .212), (.170, -.265, .140), (.245, -.190, .262), 7), lambda t: .036 * (1 - t) ** .6 + .008, 7), PAINTED, beard,
          sharp=80, mirror=True)
    for i in range(4):
        a = math.radians(120 + i * 40)
        b.add(*tuft(polar(.200, a, .340), polar(.300, a, .070), .150, .060, polar(1, a, .3), .03), PAINTED, beard2 if i % 2 else beard, sharp=75)

    for x, z, w, tone in ((.330, .950, .175, srgb("#fff6e6")), (.450, .770, .140, srgb("#e7d9c6"))):
        b.add(*tuft((.110, .060, .560), (x, .120, z), w, .060, (-.2, -1, .2), -.06), PAINTED, tone, sharp=75)
    _bicorne(b, srgb("#3a2f4d"), srgb("#1f182e"))
    return b.finish()


PIRATE_HEADS = {"cannoneer": head_cannoneer, "boatswain": head_boatswain, "captain": head_captain}
