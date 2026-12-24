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
    b.add(*ball((.020, -.330, .490), (.011, .012, .015), 7, 4), PAINTED, BLACK, sharp=80, mirror=True)
    # Horns curl outwards, back, down and round to the front.
    path = [Vector((.090, .030, .500)), Vector((.150, .025, .575))]
    for k in range(1, 21):
        t = 5.6 * k / 20
        size = .165 - .013 * t
        path.append(Vector((.205 + .026 * t + .64 * size * math.sin(t), .030 + .77 * size * math.sin(t), .455 + size * math.cos(t))))
    b.add(*tube(path, lambda t: .080 * (1 - t) ** .7 + .012, 10), PAINTED, lambda p: mix(horn_dark, horn, .5 + .5 * math.sin(p.z * 70 + p.y * 50)),
          sharp=80, mirror=True)
    # A gem burns on the forehead of the skull.
    b.add(*lathe([(.040, -.012), (.040, .012), (.018, .030)], 6), RUNE, WHITE, sharp=20, matrix=frame((0, -.135, .632), (0, -.55, .83), (0, 0, 1)))
    return b.finish()


def head_chronomancer(mats):
    """A living clock: the dial is the face and the hands are the moustache."""
    b = Builder("Head_Chronomancer", mats)
    dial, dial_edge, ink = srgb("#fff6dc"), srgb("#e9d3a0"), srgb("#2a2358")
    robe, robe_dark, star = srgb("#4a55c8"), srgb("#262a72"), srgb("#ffd75e")
    neck(b, robe_dark)
    upright, tilted = pose()
    b.transform = upright
    v, f = lathe([(.150, .165), (.262, .140), (.300, .050), (.275, -.010), (.225, .000)], 24, lambda a, i: (1, -.050 * max(0, math.cos(a)) if i < 2 else 0))
    b.add(v, f[:-2], PAINTED, lambda p: mix(robe_dark, robe, (p.z + .01) / .15), solid=.020, sharp=60)
    b.add(*ball((0, -.292, .035), (.036, .022, .036), 10, 6), METAL, GOLD, sharp=80)

    b.transform = tilted
    # The case of the clock is a thick coin that looks forward.
    face = Matrix.Translation((0, -.060, .335)) @ Matrix.Rotation(math.radians(90), 4, "X")
    b.add(*lathe([(.225, -.200), (.292, -.130), (.312, -.030), (.312, .040), (.296, .062)], 36), PAINTED,
          lambda p: mix(robe_dark, robe, (p.z + .20) / .20), matrix=face, sharp=50)
    b.add(*tube([(.298 * math.cos(t), .298 * math.sin(t), .062) for t in (2 * math.pi * k / 40 for k in range(40))], .034, 8, closed=True), METAL, GOLD,
          matrix=face, sharp=80)
    v, f = ball((0, 0, .050), (.284, .284, .075), 36, 10)
    b.add(v, f, PAINTED, lambda p: mix(dial, dial_edge, (math.hypot(p.x, p.y) - .19) / .08), matrix=face, sharp=80)

    def on_dial(x, y, lift=.004):
        return Vector((x, y, .050 + .075 * math.sqrt(max(0, 1 - (x * x + y * y) / .284 ** 2)) + lift))

    for k in range(12):
        a = 2 * math.pi * k / 12
        inner = .205 if k % 3 == 0 else .222
        b.add(*tube([on_dial(math.sin(a) * q, math.cos(a) * q) for q in (inner, .246)], .014 if k % 3 == 0 else .009, 6), PAINTED, ink, matrix=face, sharp=80)
    for side in (1, -1):
        m = face @ Matrix.Translation(on_dial(side * .098, .058, -.004)) @ Matrix.Rotation(side * .16, 4, "Y") @ Matrix.Scale(.054, 4)
        for pos, rad, tone in (((0, 0, .02), (1.12, 1.2, .25), BLACK), ((0, 0, .08), (.95, 1.03, .28), WHITE),
                               ((side * -.10, -.08, .24), (.58, .68, .16), srgb("#3f7be8")), ((side * -.12, -.08, .34), (.30, .40, .10), BLACK),
                               ((.10, .24, .40), (.17, .17, .08), WHITE)):
            b.add(*ball(pos, rad, 12, 6), PAINTED, tone, matrix=m, sharp=80)
        b.add(*tube([on_dial(side * x, y, .012) for x, y in ((.045, .142), (.100, .168), (.155, .146))], .015, 6), PAINTED, ink, matrix=face, sharp=80)
    # The hands show ten past eight, like a drooping moustache.
    for x, y, w in ((.158, -.108, .036), (-.142, -.096, .042)):
        tip, root, out = on_dial(x, y, .020), on_dial(0, -.030, .024), Vector((0, 0, 1))
        side_way = (tip - root).normalized().cross(out) * w
        mid = root.lerp(tip, .60)
        pts = [root - side_way * .3, root + side_way * .3, mid + side_way, tip, mid - side_way]
        b.add([p + out * dz for dz in (-.006, .014) for p in pts],
              [tuple(range(5)), tuple(range(5, 10))] + [(k, (k + 1) % 5, 5 + (k + 1) % 5, 5 + k) for k in range(5)], PAINTED, ink, matrix=face, sharp=30)
    b.add(*ball(on_dial(0, -.030, .030), (.042, .042, .034), 14, 8), METAL, GOLD, matrix=face, sharp=80)
    b.add(*tube([on_dial(x, -.168 + .9 * x * x, .004) for x in (-.050, -.025, 0, .025, .050)], .010, 6), PAINTED, ink, matrix=face, sharp=80)

    # Two bells with a hammer between them.
    for side in (1, -1):
        m = Matrix.Translation((side * .185, .020, .640)) @ Matrix.Rotation(math.radians(side * 32), 4, "Y")
        b.add(*lathe([(.030, -.060), (.030, .010), (.128, .010), (.130, .032), (.112, .085), (.068, .122), (.020, .134)], 20), METAL, GOLD, matrix=m, sharp=50)
        b.add(*ball((0, 0, .142), (.024, .024, .024), 9, 5), METAL, GOLD, matrix=m, sharp=80)
    b.add(*tube([(0, .010, .600), (0, .010, .760)], .016, 6), PAINTED, ink, sharp=80)
    b.add(*loft([(-.045, .770, .034, .034, .034), (.065, .770, .034, .034, .034)], 10), PAINTED, ink, sharp=50)
    # Stars on the back of the case.
    for x, z, s in ((0, .340, .070), (.120, .430, .040), (-.130, .260, .045), (-.090, .450, .032), (.110, .230, .034)):
        pts = [(math.sin(k * math.pi / 5) * s * (1 if k % 2 == 0 else .45), math.cos(k * math.pi / 5) * s * (1 if k % 2 == 0 else .45), 0) for k in range(10)]
        b.add(pts + [(0, 0, .014)], [(k, (k + 1) % 10, 10) for k in range(10)], PAINTED, star, matrix=frame((x, .143, z), (0, 1, 0), (0, 0, 1)), sharp=80)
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
    # Glowing marks on the cheeks.
    for x, z in ((.150, .248), (.178, .222)):
        at, n = on_ball(c, r, x, z, .002)
        b.add(*ball((0, 0, 0), (.016, .016, .006), 8, 4), RUNE, WHITE, matrix=frame(at, n, (0, 0, 1)), sharp=80)
        at, n = on_ball(c, r, -x, z, .002)
        b.add(*ball((0, 0, 0), (.016, .016, .006), 8, 4), RUNE, WHITE, matrix=frame(at, n, (0, 0, 1)), sharp=80)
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
