"""Heads of the pawns that complete the Barbarian Clan and the Circle of Mages, built like those in heads.py."""
import math

from mathutils import Matrix, Vector

from heads import BLACK, GOLD, eye, fur_ring, neck, pose
from meshkit import (METAL, PAINTED, RUNE, WHITE, Builder, ball, band, curve, frame, lathe, loft, mix, on_ball, polar, shell,
                     srgb, tube, tuft)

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
    """A mage of time, in his prime but white at the temples."""
    b = Builder("Head_Chronomancer", mats)
    skin, hair, grey = srgb("#e6ad84"), srgb("#2f2b5c"), srgb("#e9ecf7")
    neck(b, skin)
    _, tilted = pose()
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
    for root, tip, w, tone in (((-.006, -.175, .512), (.215, -.160, .418), .085, hair), ((.215, -.090, .420), (.262, -.110, .200), .075, grey)):
        b.add(*tuft(root, tip, w, .045, (.4, -1, .3), .025), PAINTED, tone, sharp=75, mirror=True)
    for i in range(5):
        a = math.radians(120 + i * 30)
        b.add(*tuft(polar(.200, a, .300), polar(.290, a, .050), .120, .055, polar(1, a, .3), .03), PAINTED, hair, sharp=75)
    # A white lock swept up and back over the top, between two dark ones.
    b.add(*tuft((0, -.165, .490), (0, .120, .770), .100, .075, (0, -.8, .6), .060), PAINTED, grey, sharp=75)
    b.add(*tuft((.075, -.130, .490), (.120, .130, .690), .085, .065, (.3, -.8, .6), .050), PAINTED, hair, sharp=75, mirror=True)
    return b.finish()


def _shield(b, matrix, width, height, rim):
    """A shield with a flat top and a point at the bottom, facing +Z of the matrix, with a gold rim."""
    light, dark, steps = srgb("#6cc0fb"), srgb("#2f7fd6"), 6

    def outline(size, z):
        side = [(1 - (k / steps) ** 2.1, .72 - 1.72 * k / steps) for k in range(1, steps)]
        points = [(-1, .72), (-.5, .80), (0, .92), (.5, .80), (1, .72)] + side + [(0, -1)] + [(-x, y) for x, y in reversed(side)]
        return [(x * width * size, y * height * size, z) for x, y in points]

    edge = outline(1, 0)
    n = len(edge)
    faces = [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)]
    faces += [(n + k, 2 * n, n + (k + 1) % n) for k in range(n)] + [((k + 1) % n, 2 * n + 1, k) for k in range(n)]
    b.add(edge + outline(.62, .045) + [(0, 0, .060), (0, 0, -.030)], faces, PAINTED,
          lambda p: mix(dark, light, (p.y / height + .7) / 1.2), matrix=matrix, sharp=80)
    b.add(*tube(edge, rim, 6, closed=True), METAL, GOLD, matrix=matrix, sharp=80)


def head_runemage(mats):
    """A mage who protects others. One great shield rises behind her head, so that its use is clear on a small screen."""
    b = Builder("Head_Runemage", mats)
    skin, hair, hair2 = srgb("#8f5a43"), srgb("#f4f1ff"), srgb("#b8b4e6")
    cloth, cloth_dark = srgb("#2f7fb8"), srgb("#1b3f73")
    neck(b, skin)
    upright, tilted = pose()
    b.transform = upright
    v, f = lathe([(.150, .150), (.250, .150), (.292, .060), (.268, -.010), (.225, .000)], 20, lambda a, i: (1, -.060 * max(0, math.cos(a)) if i < 2 else 0))
    b.add(v, f[:-2], PAINTED, lambda p: mix(cloth_dark, cloth, (p.z + .01) / .15), solid=.022, sharp=60)
    b.add(*tube([polar(.296, 2 * math.pi * k / 24, .050) for k in range(24)], .018, 6, closed=True), METAL, GOLD, sharp=80)

    b.transform = tilted
    c, r = (0, 0, .300), (.232, .220, .245)
    b.add(*ball(c, r, 20, 11), PAINTED, skin, sharp=80)
    b.add(*ball((0, -.234, .270), (.032, .034, .030), 10, 6), PAINTED, srgb("#7a4835"), sharp=80)
    eye(b, c, r, .096, .330, .054, srgb("#19c9b4"))
    b.add(*tuft((.032, -.232, .412), (.185, -.165, .430), .030, .024, (.3, -1, .4), .016), PAINTED, hair2, sharp=75, mirror=True)
    b.add(*band(c, r, .060, lambda u: .168 + .022 * u * u, lambda u: .194 + .010 * u * u, .005, 10, 2), PAINTED, srgb("#c4506a"), sharp=80)
    # White hair in a few large locks, parted in the middle, with a gem.
    v, f, _ = shell((0, .030, .325), (.278, .262, .272), 52, 24, 8)
    b.add(v, f, PAINTED, lambda p: mix(hair2, hair, (p.z - .20) / .22), sharp=75)
    for root, tip, w in (((-.006, -.170, .560), (.235, -.190, .395), .115), ((.225, -.090, .420), (.275, -.150, .100), .110)):
        b.add(*tuft(root, tip, w, .055, (.4, -1, .3), .030), PAINTED, hair, sharp=75, mirror=True)
    for i in range(5):
        a = math.radians(110 + i * 35)
        b.add(*tuft(polar(.215, a, .330), polar(.320, a, .075), .145, .060, polar(1, a, .3), .03), PAINTED, hair2 if i % 2 else hair, sharp=75)
    b.add(*lathe([(.046, -.01), (.046, .014), (.020, .036)], 6), RUNE, WHITE, sharp=20, matrix=frame((0, -.250, .496), (0, -1, .35), (0, 0, 1)))

    # The shield leans back, so that it is seen whole from above.
    m = Matrix.Translation((0, .130, .630)) @ Matrix.Rotation(math.radians(78), 4, "X")
    _shield(b, m, .255, .295, .030)
    gem = [(0, .180, .030), (.095, .065, .030), (0, -.080, .030), (-.095, .065, .030), (0, .060, .085)]
    b.add(gem, [(k, (k + 1) % 4, 4) for k in range(4)], RUNE, WHITE, matrix=m, sharp=20)
    return b.finish()


SET_HEADS = {"shaman": head_shaman, "chronomancer": head_chronomancer, "runemage": head_runemage}
