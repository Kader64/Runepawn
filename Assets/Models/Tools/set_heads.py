"""Heads of the pawns that complete the Barbarian Clan and the Circle of Mages, built like those in heads.py."""
import math

from mathutils import Matrix, Vector

from heads import BLACK, GOLD, eye, fur_ring, neck, pose
from meshkit import (METAL, PAINTED, RUNE, WHITE, Builder, ball, band, curve, frame, glyph, lathe, loft, mix, on_ball, polar, shell,
                     srgb, tube, tuft)


def _rune(b, index, size, stroke, matrix):
    b.add(*glyph(index, size, stroke, .012), RUNE, WHITE, matrix=matrix, sharp=30)


def head_shaman(mats):
    """An old seer under the skull of a ram. The curled horns keep him apart from the other barbarians."""
    b = Builder("Head_Shaman", mats)
    skin, hair, hair2 = srgb("#b9764f"), srgb("#dfe3ea"), srgb("#a3abc0")
    bone, bone_dark, horn, horn_dark = srgb("#f3e8cf"), srgb("#c4ae88"), srgb("#8a6a4c"), srgb("#4a3530")
    cloth, cloth_dark = srgb("#b5432f"), srgb("#6d2330")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    # Feathered collar with a string of teeth.
    fur_ring(b, 12, .10, .300, .16, .000, .098, .034, lambda i, a: cloth if i % 2 else cloth_dark)
    for i in range(7):
        a = math.radians(-54 + 18 * i)
        b.add(*tuft(polar(.262, a, .070), polar(.318, a, -.035 - .02 * (i % 2)), .036, .030, polar(1, a, .2)), PAINTED, bone, sharp=60)

    b.transform = tilted
    c, r = (0, 0, .285), (.232, .220, .240)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.246, .262), (.050, .060, .048), 12, 7), PAINTED, srgb("#a35f40"), sharp=80)
    eye(b, c, r, .094, .328, .046, srgb("#19c9b4"))
    b.add(*tuft((.024, -.238, .372), (.205, -.165, .418), .034, .030, (.3, -1, .5), .018), PAINTED, hair, sharp=75, mirror=True)
    # Glowing paint of the spirits under the eyes and on the chin.
    for x, high, low in ((.080, .262, .212), (.122, .268, .205), (.162, .278, .220)):
        b.add(*tube([on_ball(c, r, x, high + (low - high) * k / 3, .003)[0] for k in range(4)], .012, 6), RUNE, WHITE, sharp=80, mirror=True)
    b.add(*band(c, r, .062, lambda u: .162 + .010 * u * u, lambda u: .182 + .006 * u * u, .006, 10, 2), PAINTED, srgb("#5a1f22"), sharp=80)
    # Thin beard in one plait with a gold ring, and long locks beside the face.
    b.add(*tuft((0, -.185, .125), (0, -.290, -.060), .085, .055, (0, -1, .2), .025), PAINTED, hair, sharp=75)
    b.add(*lathe([(.034, -.016), (.042, 0), (.034, .016)], 10), METAL, GOLD, matrix=Matrix.Translation((0, -.278, -.030)))
    for x, y, tx, ty, tz, tone in ((.215, -.040, .275, -.130, -.050, hair), (.225, .030, .325, -.030, -.020, hair2)):
        b.add(*tuft((x, y, .300), (tx, ty, tz), .080, .055, (.5, -1, .1), .030), PAINTED, tone, sharp=75, mirror=True)
    for i in range(7):
        a = math.radians(90 + i * 30)
        b.add(*tuft(polar(.190, a, .330), polar(.330, a, .060 + .03 * (i % 2)), .100, .050, polar(1, a, .3), .03), PAINTED, hair2 if i % 2 else hair, sharp=75)

    # The skull: dome, long nose above the brow, dark eye holes and teeth.
    v, f, _ = shell((0, .035, .345), (.275, .262, .265), 64)
    b.add(v, f, PAINTED, lambda p: mix(bone_dark, bone, (p.z - .36) / .16), sharp=75)
    b.add(*loft([(-.050, .575, .150, .072, .080), (-.150, .555, .120, .062, .060), (-.250, .515, .078, .048, .040), (-.325, .480, .046, .030, .028)], 14),
          PAINTED, lambda p: mix(bone, bone_dark, (-.22 - p.y) / .10), subdiv=1, sharp=75)
    at = frame((.098, -.172, .565), (.62, -.70, .42), (0, 0, 1))
    b.add(*ball((0, 0, 0), (.046, .040, .020), 12, 6), PAINTED, BLACK, matrix=at, sharp=80, mirror=False)
    b.add(*ball((0, 0, 0), (.046, .040, .020), 12, 6), PAINTED, BLACK, matrix=frame((-.098, -.172, .565), (-.62, -.70, .42), (0, 0, 1)), sharp=80)
    # Horns curl outwards, back, down and round to the front.
    path = [Vector((.090, .030, .500)), Vector((.150, .025, .575))]
    for k in range(1, 17):
        t = 5.6 * k / 16
        size = .165 - .013 * t
        path.append(Vector((.205 + .026 * t + .64 * size * math.sin(t), .030 + .77 * size * math.sin(t), .455 + size * math.cos(t))))
    b.add(*tube(path, lambda t: .080 * (1 - t) ** .7 + .012, 8), PAINTED, lambda p: mix(horn_dark, horn, .5 + .5 * math.sin(p.z * 70 + p.y * 50)),
          sharp=80, mirror=True)
    # A gem burns on the forehead of the skull.
    b.add(*lathe([(.040, -.012), (.040, .012), (.018, .030)], 6), RUNE, WHITE, sharp=20, matrix=frame((0, -.135, .632), (0, -.55, .83), (0, 0, 1)))
    return b.finish()


def head_chronomancer(mats):
    """A mage of time, in his prime but white at the temples. He wears an hourglass as a crown."""
    b = Builder("Head_Chronomancer", mats)
    skin, hair, grey = srgb("#e6ad84"), srgb("#2f2b5c"), srgb("#e9ecf7")
    robe, robe_dark = srgb("#4a55c8"), srgb("#23276b")
    glass, sand, sand_dark = srgb("#d5f1ff"), srgb("#ffc93f"), srgb("#f09a28")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    # The collar stands high behind the head and is open at the front.
    def opening(a):
        return max(0, math.cos(a)) ** .6

    v, f = lathe([(.225, .000), (.285, -.005), (.300, .080), (.335, .210), (.375, .340)], 28,
                 lambda a, i: (1 - .10 * opening(a) * (i > 2), -(0, 0, .02, .15, .27)[i] * opening(a)))
    b.add(v, f[:-2], PAINTED, lambda p: mix(robe_dark, robe, p.z / .30), solid=.022, sharp=60)
    edge = [polar(.375 * (1 - .10 * opening(a)), a, .340 - .27 * opening(a)) for a in (2 * math.pi * k / 28 for k in range(28))]
    b.add(*tube(edge, .017, 6, closed=True), METAL, GOLD, sharp=80)

    b.transform = tilted
    c, r = (0, 0, .290), (.232, .220, .245)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.244, .268), (.038, .050, .044), 10, 6), PAINTED, srgb("#d38a66"), sharp=80)
    eye(b, c, r, .094, .325, .050, srgb("#8a5cf0"))
    b.add(*tuft((.030, -.236, .382), (.205, -.165, .440), .034, .030, (.3, -1, .5), .016), PAINTED, hair, sharp=75, mirror=True)
    # A curled moustache and a pointed beard.
    b.add(*tuft((.006, -.246, .212), (.180, -.215, .222), .036, .032, (.1, -1, .3), -.035), PAINTED, hair, sharp=75, mirror=True)
    b.add(*tuft((0, -.180, .130), (0, -.285, -.030), .078, .055, (0, -1, .2), .025), PAINTED, hair, sharp=75)
    # Hair parted in the middle, white at the temples.
    v, f, _ = shell((0, .030, .322), (.262, .250, .258), 50)
    b.add(v, f, PAINTED, hair, sharp=75)
    for root, tip, w, tone in (((-.006, -.165, .545), (.212, -.180, .440), .085, hair), ((.215, -.090, .420), (.262, -.110, .200), .075, grey)):
        b.add(*tuft(root, tip, w, .045, (.4, -1, .3), .025), PAINTED, tone, sharp=75, mirror=True)

    # The hourglass.
    seat = Matrix.Translation((0, .035, .570)) @ Matrix.Diagonal((1.15, 1.15, .84, 1))
    for z in (0, .330):
        b.add(*lathe([(.150, -.022), (.162, 0), (.150, .022)], 20), METAL, GOLD, matrix=seat @ Matrix.Translation((0, 0, z)), sharp=50)

    def filling(p):
        falls = p.z < .085 or .165 < p.z < .225
        return mix(sand_dark, sand, p.z / .10) if falls else glass

    b.add(*lathe([(.085, .020), (.116, .050), (.116, .080), (.108, .090), (.030, .160), (.030, .170), (.092, .220), (.102, .230), (.116, .255),
                  (.116, .280), (.085, .310)], 18), PAINTED, filling, matrix=seat, sharp=80)
    for a in (math.radians(60), math.radians(180), math.radians(300)):
        b.add(*tube([polar(.132, a, .01), polar(.132, a, .32)], .014, 6), METAL, GOLD, matrix=seat, sharp=80)
    return b.finish()


def head_runemage(mats):
    """A stone carver whose rune stones float around her head like a crown."""
    b = Builder("Head_Runemage", mats)
    skin, hair, hair2 = srgb("#8f5a43"), srgb("#f4f1ff"), srgb("#b8b4e6")
    cloth, cloth_dark, stone, stone_dark = srgb("#2f7fb8"), srgb("#1b3f73"), srgb("#8b93ad"), srgb("#4c5371")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    v, f = lathe([(.150, .150), (.250, .150), (.292, .060), (.268, -.010), (.225, .000)], 24, lambda a, i: (1, -.060 * max(0, math.cos(a)) if i < 2 else 0))
    b.add(v, f[:-2], PAINTED, lambda p: mix(cloth_dark, cloth, (p.z + .01) / .15), solid=.022, sharp=60)
    b.add(*tube([polar(.296, 2 * math.pi * k / 28, .050) for k in range(28)], .015, 6, closed=True), METAL, GOLD, sharp=80)

    b.transform = tilted
    c, r = (0, 0, .300), (.232, .220, .245)
    b.add(*ball(c, r, 22, 12), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.234, .270), (.032, .034, .030), 10, 6), PAINTED, srgb("#7a4835"), sharp=80)
    eye(b, c, r, .096, .330, .052, srgb("#19c9b4"))
    b.add(*tuft((.035, -.232, .408), (.180, -.165, .428), .022, .020, (.3, -1, .4), .016), PAINTED, hair2, sharp=75, mirror=True)
    b.add(*band(c, r, .058, lambda u: .172 + .022 * u * u, lambda u: .192 + .012 * u * u, .005, 12, 2), PAINTED, srgb("#c4506a"), sharp=80)
    # White hair cut at the chin, with a fringe parted in the middle.
    v, f, _ = shell((0, .030, .325), (.278, .262, .272), 52)
    b.add(v, f, PAINTED, lambda p: mix(hair2, hair, (p.z - .20) / .22), sharp=75)
    for root, tip, w, tone in (((-.006, -.170, .560), (.225, -.190, .395), .105, hair), ((.120, -.150, .530), (.282, -.120, .290), .100, hair2),
                               ((.230, -.080, .400), (.262, -.165, .110), .095, hair), ((.250, .010, .360), (.312, -.055, .080), .100, hair2)):
        b.add(*tuft(root, tip, w, .050, (.4, -1, .3), .030), PAINTED, tone, sharp=75, mirror=True)
    for i in range(6):
        a = math.radians(105 + i * 30)
        b.add(*tuft(polar(.215, a, .330), polar(.320, a, .075), .125, .055, polar(1, a, .3), .03), PAINTED, hair2 if i % 2 else hair, sharp=75)
    # Gold circlet with a gem.
    b.add(*tube([Vector((.256 * math.sin(t), .030 - .266 * math.cos(t), .462 + .034 * math.cos(t))) for t in (2 * math.pi * k / 30 for k in range(30))], .017, 6,
                closed=True), METAL, GOLD, sharp=80)
    b.add(*lathe([(.040, -.01), (.040, .014), (.018, .034)], 6), RUNE, WHITE, sharp=20, matrix=frame((0, -.250, .496), (0, -1, .35), (0, 0, 1)))

    # Five stones in an arch, the largest at the top. They lean back, so that the signs are readable from above.
    outline = [(-.62, -1), (.55, -1), (.80, -.35), (.70, .60), (.18, 1), (-.45, .86), (-.80, .25)]
    for i, (angle, size) in enumerate(((0, .125), (42, .105), (-42, .105), (80, .088), (-80, .088))):
        t = math.radians(angle)
        m = Matrix.Translation((.375 * math.sin(t), .050, .375 + .375 * math.cos(t))) @ Matrix.Rotation(t, 4, "Y") @ Matrix.Rotation(math.radians(66), 4, "X")
        pts = [(x * size * .74, z * size) for x, z in outline]
        n = len(pts)
        b.add([(x, y, d) for d in (-.040, .040) for x, y in pts],
              [tuple(range(n)), tuple(range(n, 2 * n))] + [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)], PAINTED,
              lambda p, s=size: mix(stone_dark, stone, (p.y + s) / (1.4 * s)), matrix=m, bevel=.012, sharp=30)
        for turn in (0, 180):  # the sign is on both sides
            _rune(b, (5, 1, 3, 6, 2)[i], size * .56, .013, m @ Matrix.Rotation(math.radians(turn), 4, "Y") @ Matrix.Translation((0, 0, .041)))
    return b.finish()


SET_HEADS = {"shaman": head_shaman, "chronomancer": head_chronomancer, "runemage": head_runemage}
