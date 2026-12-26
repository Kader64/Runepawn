"""Builds the effect scenes. Run build_textures.py first if a texture is missing.

python3 Assets/Effects/Tools/build_effects.py
"""
import math

from scene import BEAM, FLAT, SPRITE, Effect

WHITE, CREAM, GOLD, ORANGE = "#ffffff", "#fff1c9", "#ffc933", "#ff7a1f"
RUNE, RUNE_DARK = "#4ff2dc", "#0f9fa8"
VIOLET, VIOLET_DARK = "#a35bff", "#4d1fb0"
TOXIC, TOXIC_DARK = "#a6f02e", "#2f9a2a"
# Shared effects have one colour each, whoever causes them. The dictionary is in Docs/project-description.md.
STUN, SHIELD, RAGE, POISON, SPEED, RENEWAL = "#e0a010", "#6fd0ff", "#ff3b30", "#7bd957", "#ffffff", "#a35bff"

POP = ((0, 0), (.18, 1), (.55, .9), (1, 0))  # appears quickly, then shrinks away
SWELL = ((0, .35), (.3, .85), (1, 1))  # keeps growing
FADE = lambda *codes: [(i / len(codes), code, 1) for i, code in enumerate(codes)] + [(1, codes[-1], 0)]  # noqa: E731


def ground_ring(e, name, code, size, life, start=0.0, height=.04):
    e.particles(name, e.picture("ring", FLAT, False, False), FADE(code, code), life, size=(size, size), grow=SWELL,
                at=(0.0, height, 0.0), start=start)


def flash(e, code, size, life=.3, start=0.0, height=.7):
    e.particles("Flash", e.picture("glow", SPRITE, True, True), FADE(WHITE, code), life, size=(size, size),
                grow=((0, .4), (.3, 1), (1, .7)), at=(0.0, height, 0.0), start=start)


def smoke(e, name, codes, amount, size, life, speed, start=0.0, area=("ring", .3, .2, .1), rise=.5, at=(0.0, .15, 0.0)):
    """Round puffs that shrink instead of fading, like the solid shapes of the models."""
    e.particles(name, e.ball(), [(i / max(1, len(codes) - 1), c, 1) for i, c in enumerate(codes)], life, amount, size, POP, at, start,
                .92, (0.0, .35, 0.0), 180, speed, rise, 2.5, area, outward=2.0, uneven=.3)


def pawn_move():
    e = Effect("pawn_move", .7)
    ground_ring(e, "Ring", CREAM, 1.5, .35)
    smoke(e, "Dust", ("#fff3d6", "#d9c39a"), 9, (.16, .28), .5, (.5, .9), area=("ring", .4, .35, .05), at=(0.0, .08, 0.0))
    e.save()


def pawn_capture():
    e = Effect("pawn_capture", 1.4)
    e.particles("Impact", e.picture("impact", SPRITE, False, True), [(0, WHITE, 1), (.35, GOLD, 1), (1, "#ff4a1c", 1)], .38,
                size=(2.1, 2.1), grow=((0, .3), (.25, 1), (.6, .95), (1, 0)), at=(0.0, .7, 0.0), turn=(-20, 20))
    ground_ring(e, "Ring", "#ff6a2a", 3.2, .5)
    smoke(e, "Smoke", ("#fff0d8", "#b9a3c9", "#6d5a8e"), 12, (.30, .55), .95, (.8, 1.7), start=.06, area=("ball", .3), at=(0.0, .35, 0.0))
    stone = e.solid("BoxMesh", size=(1.0, .75, .85))
    e.particles("Stones", stone, [(0, "#a9a6c4", 1), (1, "#7d7a9c", 1)], 1.0, 14, (.10, .21), ((0, 1), (.75, 1), (1, 0)), (0.0, .5, 0.0),
                spread_out=1.0, spread=62, speed=(2.6, 4.4), gravity=-9.8, along=True, area=("ball", .2), uneven=.25)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .8, 7, (.26, .42), POP, (0.0, .8, 0.0),
                spread=85, speed=(2.0, 3.2), gravity=-3, damping=1.5, spin=260, turn=(0, 360))
    e.save()


def pawn_leave_base():
    e = Effect("pawn_leave_base", 1.5)
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, WHITE, 0), (.15, RUNE, 1), (.7, RUNE, 1), (1, RUNE_DARK, 0)], 1.2,
                size=(1.9, 1.9), grow=((0, .5), (.25, 1), (1, 1)), at=(0.0, .04, 0.0), spin=70, flat=True)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, RUNE, 0), (.2, RUNE, .75), (.6, RUNE, .5), (1, RUNE, 0)], 1.0,
                size=(2.4, 2.4), grow=((0, .5), (.3, 1), (1, 1)), at=(0.0, .02, 0.0))
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, False), FADE(WHITE, RUNE), .8, 18, (.28, .5), POP, (0.0, .1, 0.0),
                spread_out=.35, spread=6, speed=(1.3, 2.6), area=("ring", .55, .35, .2), uneven=.3)
    ground_ring(e, "Ring", RUNE, 2.8, .5, start=.42)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .8, 6, (.2, .32), POP, (0.0, 1.0, 0.0), .42,
                spread=60, speed=(1.6, 2.4), gravity=-3, spin=200, turn=(0, 360))
    e.save()


def confetti():
    e = Effect("confetti", 2.4)
    flash(e, CREAM, 2.4, .3, height=.8)
    paper = e.solid("BoxMesh", size=(1.0, .12, .6))
    for name, code in (("Pink", "#ff4f8f"), ("Teal", "#22d3b8"), ("Blue", "#4a8dff"), ("Gold", GOLD)):
        e.particles("Paper" + name, paper, [(0, code, 1), (1, code, 1)], 2.1, 9, (.12, .19), ((0, 1), (.8, 1), (1, 0)), (0.0, .5, 0.0),
                    spread=34, speed=(4.6, 7.4), gravity=-5, damping=1.6, along=True, flat=True, spin=300, turn=(0, 360), uneven=.2)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (.4, GOLD, 1), (1, ORANGE, 1)], 1.3, 7, (.26, .42), POP,
                (0.0, .6, 0.0), spread=40, speed=(3.4, 5.2), gravity=-5, spin=240, turn=(0, 360), uneven=.25)
    e.save()


def ability_scent():
    e = Effect("ability_scent", 1.2, 0)
    ground_ring(e, "Ring", ORANGE, 2.2, .5)
    e.particles("Paw", e.picture("paw", SPRITE, False, True), [(0, CREAM, 1), (.3, GOLD, 1), (.75, ORANGE, 1), (1, ORANGE, 0)], 1.0,
                size=(.95, .95), grow=((0, .2), (.15, 1.0), (.25, .85), (1, .85)), at=(0.0, 1.55, 0.0), speed=(.45, .45))
    e.particles("Trail", e.picture("sparkle", SPRITE, True, False), FADE(CREAM, ORANGE), .75, 22, (.28, .5), POP, (0.0, .15, 0.0), spread_out=.45,
                spread=8, speed=(1.3, 2.1), area=("ring", .6, .5, .1), uneven=.3)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .5, 8, (.3, .5), POP, (0.0, 1.0, 0.0), .15,
                spread_out=.5, area=("ball", .6))
    e.save()


def ability_fools_immunity():
    e = Effect("ability_fools_immunity", 1.3, .15)
    e.particles("Shield", e.picture("jester_shield", SPRITE, False, True), [(0, WHITE, 0), (.1, WHITE, 1), (.75, WHITE, .95), (1, WHITE, 0)], 1.0,
                size=(2.1, 2.1), grow=((0, .3), (.14, 1), (.24, .88), (.34, .97), (.44, .92), (.85, .92), (1, 1)), at=(0.0, .78, 0.0))
    ground_ring(e, "Ring", "#ff4f9a", 2.6, .5)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .8, 8, (.2, .34), POP, (0.0, .8, 0.0), .1,
                spread=180, speed=(1.9, 2.6), damping=2.0, spin=240, turn=(0, 360))
    for name, code in (("BellsPink", "#ff4f9a"), ("BellsTeal", "#22cdb0")):
        e.particles(name, e.ball(), [(0, code, 1), (1, code, 1)], .8, 6, (.12, .2), POP, (0.0, .8, 0.0), .05, spread=180, speed=(1.8, 2.8),
                    gravity=-3, damping=1.5)
    e.save()


def ability_teleport():
    e = Effect("ability_teleport", 1.5, .52, "both")
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, WHITE, 0), (.12, VIOLET, 1), (.7, VIOLET, 1), (1, VIOLET_DARK, 0)], 1.3,
                size=(2.2, 2.2), grow=((0, .3), (.3, 1), (1, 1)), at=(0.0, .04, 0.0), spin=-160, flat=True)
    e.particles("Beam", e.picture("beam", BEAM, False, False), [(0, VIOLET, 0), (.5, VIOLET, .7), (.65, "#d9b3ff", .9), (1, VIOLET, 0)], .95,
                size=(2.6, 2.6), grow=((0, .3), (.5, .8), (.6, 1), (1, .35)), at=(0.0, .02, 0.0))
    e.particles("Rising", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, "#c79bff"), .6, 20, (.3, .5), POP, (0.0, .1, 0.0),
                spread_out=.3, spread=4, speed=(2.0, 3.4), area=("ring", .7, .55, .1), uneven=.2)
    flash(e, "#c08cff", 3.4, .35, start=.5, height=.8)
    ground_ring(e, "Ring", VIOLET, 3.2, .5, start=.52)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, WHITE, 1), (.4, "#d9b3ff", 1), (1, VIOLET, 1)], .8, 9, (.2, .36), POP,
                (0.0, .9, 0.0), .52, spread=100, speed=(1.8, 3.0), damping=1.8, spin=220, turn=(0, 360))
    smoke(e, "Smoke", ("#d9b3ff", VIOLET, VIOLET_DARK), 9, (.2, .36), .75, (.6, 1.1), start=.52, area=("ring", .5, .4, .1))
    e.save()


def ability_toxic_shot():
    e = Effect("ability_toxic_shot", 1.7, .3, "target")
    # The dart flies in for 0.3 s from above and hits the pawn's body.
    e.add("Dart", "Node3D", transform="Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0)")
    parts = (("Needle", e.solid("CylinderMesh", "#dfe6f5", .3, top_radius=.03, bottom_radius=0.0, height=.24, radial_segments=8), .12),
             ("Flask", e.solid("SphereMesh", "#9bea2c", radius=.12, height=.26, radial_segments=12, rings=6), .30),
             ("Shaft", e.solid("CylinderMesh", "#8a4d28", top_radius=.035, bottom_radius=.035, height=.3, radial_segments=8), .50),
             ("Tail", e.solid("CylinderMesh", "#ff4f8f", top_radius=.15, bottom_radius=.03, height=.22, radial_segments=6), .68))
    tilt = math.radians(40)
    c, s = math.cos(tilt), math.sin(tilt)
    for name, mesh, along in parts:  # stacked along a line leaning to the left
        e.add(name, "MeshInstance3D", "Dart", cast_shadow=0, mesh=mesh,
              transform=f"Transform3D({c:.4g}, {-s:.4g}, 0, {s:.4g}, {c:.4g}, 0, 0, 0, 1, {-s * along:.4g}, {c * along:.4g}, 0)")
    away = (-s * 3.4, .75 + c * 3.4, 0.0)
    e.track("Dart", "position", [(0, away), (.3, (0.0, .75, 0.0))])
    e.track("Dart", "scale", [(.42, (1.0, 1.0, 1.0)), (.55, (.01, .01, .01))])
    e.track("Dart", "visible", [(0, "true"), (.55, "false")], steps=True)
    e.particles("Splash", e.picture("impact", SPRITE, False, True), [(0, WHITE, 1), (.4, TOXIC, 1), (1, TOXIC_DARK, 1)], .32, size=(1.5, 1.5),
                grow=((0, .3), (.3, 1), (.6, .9), (1, 0)), at=(0.0, .75, 0.0), start=.3, turn=(-30, 30))
    ground_ring(e, "Ring", TOXIC, 2.4, .5, start=.32)
    e.particles("Drops", e.ball(), [(0, TOXIC, 1), (1, TOXIC_DARK, 1)], .8, 12, (.10, .2), ((0, 1), (.7, 1), (1, 0)), (0.0, .75, 0.0), .3,
                spread=75, speed=(2.0, 3.4), gravity=-8, uneven=.2)
    smoke(e, "Cloud", (TOXIC, "#58b83a", "#2d6b3c"), 11, (.24, .44), 1.05, (.4, .8), start=.34, area=("ring", .5, .35, .3), rise=.8)
    e.particles("Bubbles", e.picture("bubble", SPRITE, False, True), [(0, "#e9ffb0", 1), (.85, TOXIC, 1), (1, WHITE, 0)], .75, 11, (.18, .36),
                ((0, .2), (.4, .9), (.9, 1), (1, 1)), (0.0, .5, 0.0), .45, spread_out=.45, spread=12, speed=(.9, 1.6),
                area=("ring", .5, .1, .4), uneven=.25)
    e.save()


def ability_place_trap():
    e = Effect("ability_place_trap", 1.5, .36)
    steel = dict(metal=.35)
    e.add("Trap", "Node3D")
    hoop = e.solid("TorusMesh", "#a9b4d6", inner_radius=.50, outer_radius=.60, rings=24, ring_segments=8, **steel)
    e.add("Hoop", "MeshInstance3D", "Trap", cast_shadow=0, mesh=hoop)
    tooth = e.solid("CylinderMesh", "#f3f6ff", top_radius=0.0, bottom_radius=.08, height=.32, radial_segments=6, **steel)
    for i in range(12):
        angle = 2 * math.pi * i / 12
        e.add(f"Tooth{i}", "MeshInstance3D", "Trap", cast_shadow=0, mesh=tooth,
              transform=f"Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {.55 * math.sin(angle):.4g}, 0.17, {.55 * math.cos(angle):.4g})")
    # Rises out of the tile around the pawn, snaps at 0.36 s together with the sound, then hides again.
    e.track("Trap", "position", [(0, (0.0, -.45, 0.0), .5), (.3, (0.0, .05, 0.0)), (.85, (0.0, .05, 0.0), 2.0), (1.2, (0.0, -.45, 0.0))])
    e.track("Trap", "rotation", [(0, (0.0, -1.6, 0.0)), (.3, (0.0, 0.0, 0.0))])
    e.track("Trap", "scale", [(0, (1.0, 1.0, 1.0)), (.3, (1.25, .8, 1.25)), (.36, (.92, 1.35, .92)), (.46, (1.0, 1.0, 1.0)), (.85, (1.0, 1.0, 1.0)),
                              (1.2, (.9, .9, .9))])
    e.track("Trap", "visible", [(0, "true"), (1.2, "false")], steps=True)
    e.particles("Sparks", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .35, 10, (.35, .6), POP, (0.0, .25, 0.0), .36,
                spread=80, speed=(1.6, 2.8), area=("ring", .55, .5, .1))
    ground_ring(e, "Ring", "#ff5b3d", 2.6, .45, start=.36)
    smoke(e, "Dust", ("#fff3d6", "#cdb58a"), 10, (.16, .3), .5, (.5, .9), start=.92, area=("ring", .45, .35, .05), at=(0.0, .06, 0.0))
    e.save()


def ability_backstab():
    e = Effect("ability_backstab", 1.2, .1)
    smoke(e, "Smoke", ("#7b74c9", "#3b3570", "#1f1b3d"), 14, (.3, .56), .85, (.8, 1.5), area=("ball", .35), at=(0.0, .5, 0.0))
    ground_ring(e, "Ring", "#5a4fc0", 2.6, .5)
    for name, start, turn in (("CutLeft", .1, -48.0), ("CutRight", .3, 48.0)):
        e.particles(name, e.picture("slash", SPRITE, False, True), [(0, WHITE, 1), (.4, RUNE, 1), (1, RUNE_DARK, 0)], .32, size=(2.3, 2.3),
                    grow=((0, .45), (.25, 1), (1, 1.0)), at=(0.0, .55, 0.0), start=start, turn=(turn, turn), spin=turn * -2.2)
    e.particles("Sparks", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, RUNE), .4, 9, (.35, .6), POP, (0.0, .8, 0.0), .32,
                spread=180, speed=(1.6, 2.8), damping=2)
    e.save()


def ability_eternal_flame():
    e = Effect("ability_eternal_flame", 1.7, .1, place="target")
    fire = [(0, WHITE, 1), (.6, WHITE, 1), (1, "#d86a5a", 1)]  # the texture has its own colours
    ground_ring(e, "Ring", ORANGE, 3.4, .55, start=.12)
    flash(e, ORANGE, 3.0, .35, start=.1, height=.5)
    flame = e.picture("flame", SPRITE, False, False)
    e.particles("FlamesOutside", flame, fire, .75, 16, (.7, 1.0), POP, (0.0, .36, 0.0), .1, spread_out=.45, spread=6, speed=(.5, 1.0),
                area=("ring", 1.0, .85, .05), uneven=.2, turn=(-8, 8))
    e.particles("FlamesInside", flame, fire, .7, 9, (.95, 1.3), POP, (0.0, .5, 0.0), spread_out=.6, spread=5, speed=(.9, 1.5),
                area=("ring", .55, .4, .05), uneven=.2, turn=(-8, 8))
    e.particles("Embers", e.picture("sparkle", SPRITE, True, True), FADE(CREAM, ORANGE), .8, 20, (.2, .4), POP, (0.0, .4, 0.0), .15,
                spread_out=.5, spread=25, speed=(1.8, 3.2), area=("ring", .8, .4, .2), uneven=.3)
    smoke(e, "Smoke", ("#7a3b52", "#4a2540", "#2c1730"), 8, (.18, .32), .8, (.7, 1.2), start=.5, area=("ring", .7, .5, .1), rise=1.2,
          at=(0.0, .7, 0.0))
    e.save()


def ability_soul_harvest():
    e = Effect("ability_soul_harvest", 1.7, .85)
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, WHITE, 0), (.15, RUNE, 1), (.7, RUNE, 1), (1, RUNE_DARK, 0)], 1.5,
                size=(2.3, 2.3), grow=((0, .4), (.25, 1), (1, 1)), at=(0.0, .04, 0.0), spin=-90, flat=True)
    # Three souls circle the pawn, close in and are swallowed at 0.85 s.
    e.add("Souls", "Node3D")
    skin, dark = e.solid("SphereMesh", RUNE, radius=.15, height=.30, radial_segments=14, rings=8), e.solid("SphereMesh", "#1b1133", radius=.036, height=.095)
    tail = e.solid("CylinderMesh", RUNE, top_radius=.115, bottom_radius=0.0, height=.46, radial_segments=12)
    for i in range(3):
        angle = 2 * math.pi * i / 3
        c, s = math.cos(angle), math.sin(angle)
        soul = f"Soul{i}"
        e.add(soul, "Node3D", "Souls", transform=f"Transform3D({c:.4g}, 0, {s:.4g}, 0, 1, 0, {-s:.4g}, 0, {c:.4g}, {s:.4g}, 0, {c:.4g})")
        e.add("Head", "MeshInstance3D", f"Souls/{soul}", cast_shadow=0, mesh=skin)
        # The tail lies behind the head: its wide end turns towards the flight direction (+X).
        e.add("Tail", "MeshInstance3D", f"Souls/{soul}", cast_shadow=0, mesh=tail, transform="Transform3D(0, 1, 0, -1, 0, 0, 0, 0, 1, -0.27, 0, 0)")
        for side in (0, 1):
            e.add(f"Eye{side}", "MeshInstance3D", f"Souls/{soul}", cast_shadow=0, mesh=dark,
                  transform=f"Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {(-.005, .085)[side]:.4g}, 0.055, {(.135, .105)[side]:.4g})")
    e.track("Souls", "rotation", [(0, (0.0, 0.0, 0.0)), (.85, (0.0, 7.5, 0.0))])
    e.track("Souls", "position", [(0, (0.0, .35, 0.0)), (.55, (0.0, 1.0, 0.0)), (.85, (0.0, 1.1, 0.0))])
    e.track("Souls", "scale", [(0, (.3, .3, .3)), (.15, (1.0, 1.0, 1.0)), (.55, (.95, .95, .95)), (.85, (.05, .05, .05))])
    e.track("Souls", "visible", [(0, "true"), (.85, "false")], steps=True)
    flash(e, RUNE, 3.0, .4, start=.82, height=1.1)
    ground_ring(e, "Ring", RUNE, 3.0, .5, start=.85)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, RUNE), .7, 14, (.3, .5), POP, (0.0, 1.1, 0.0), .85,
                spread=180, speed=(1.4, 2.4), damping=2, uneven=.2)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .75, 6, (.22, .34), POP, (0.0, 1.1, 0.0), .87,
                spread=80, speed=(1.8, 2.6), gravity=-3, spin=220, turn=(0, 360))
    e.save()


def ability_charge():
    e = Effect("ability_charge", 1.2, .1)
    e.particles("Impact", e.picture("impact", FLAT, False, False), [(0, WHITE, 1), (.4, GOLD, 1), (1, ORANGE, 1)], .4, size=(2.8, 2.8),
                grow=((0, .3), (.3, 1), (.6, .95), (1, 0)), at=(0.0, .06, 0.0), start=.1)
    e.particles("Horseshoe", e.picture("horseshoe", SPRITE, False, True), [(0, CREAM, 1), (.3, GOLD, 1), (.75, GOLD, 1), (1, ORANGE, 0)], .95,
                size=(1.0, 1.0), grow=((0, .2), (.15, 1.0), (.25, .85), (1, .85)), at=(0.0, 1.75, 0.0), speed=(.4, .4))
    ground_ring(e, "Ring", GOLD, 3.2, .45, start=.12)
    smoke(e, "Dust", ("#fff3d6", "#d9c39a", "#a98d6a"), 16, (.24, .46), .75, (1.1, 2.0), start=.1, area=("ring", .5, .4, .05), at=(0.0, .1, 0.0))
    turf = e.solid("BoxMesh", size=(1.0, .7, .8))
    e.particles("Turf", turf, [(0, "#8a5a34", 1), (1, "#5d3a24", 1)], .7, 10, (.07, .14), ((0, 1), (.75, 1), (1, 0)), (0.0, .1, 0.0), .1,
                spread=50, speed=(2.2, 3.4), gravity=-9.8, along=True, area=("ring", .4, .2, .05), uneven=.2)
    e.particles("Sparks", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .45, 9, (.35, .6), POP, (0.0, .3, 0.0), .12,
                spread=75, speed=(2.0, 3.2), area=("ring", .5, .3, .1))
    e.save()


def ability_starvation():
    e = Effect("ability_starvation", 2.1, .55)
    husk, dead = "#e0a83a", "#4b3a4f"
    # The ears stand up golden, wither at 0.55 s and fall to dust.
    ears = e.picture("ear", SPRITE, False, True)
    for i, x in enumerate((-.62, 0.0, .62)):
        e.particles(f"Ear{i}", ears, [(0, "#ffe07a", 1), (.36, husk, 1), (.55, "#8a6a4a", 1), (.85, dead, 1), (1, dead, 0)], 1.35,
                    size=(1.0, 1.0) if i == 1 else (.8, .8), grow=((0, 0), (.16, 1.1), (.26, 1), (.42, 1), (1, .55)),
                    at=(x, 2.0 if i == 1 else 1.7, 0.0), turn=(-x * 32, -x * 32), spin=x * 45)
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, GOLD, 0), (.15, GOLD, 1), (.4, husk, 1), (.6, dead, 1), (1, dead, 0)], 1.8,
                size=(2.6, 2.6), grow=((0, .4), (.2, 1), (1, 1)), at=(0.0, .04, 0.0), spin=60, flat=True)
    ground_ring(e, "RingSmall", "#6b4a6e", 2.6, .55, start=.55)
    ground_ring(e, "RingBig", "#6b4a6e", 4.6, .75, start=.62)
    smoke(e, "Dust", ("#d9b46a", "#8a6a5a", dead), 18, (.24, .46), 1.1, (1.2, 2.2), start=.55, area=("ring", .5, .35, .1), rise=.3)
    grain = e.solid("SphereMesh", radius=.35, height=1.3, radial_segments=8, rings=5)
    e.particles("Grains", grain, [(0, "#ffd65a", 1), (.5, husk, 1), (1, "#6b5030", 1)], .9, 16, (.10, .16), ((0, 1), (.8, 1), (1, 0)), (0.0, 1.8, 0.0), .5,
                spread_out=.7, spread=80, speed=(.8, 1.9), gravity=-5.5, along=True, area=("ball", .4), uneven=.2)
    e.save()


def ability_call_of_the_sea():
    e = Effect("ability_call_of_the_sea", 1.9, .3)
    sea, coral = "#35d6d0", "#ff7f73"
    # The rings run inwards, because the song pulls the enemies closer.
    for i in range(3):
        e.particles(f"Pull{i}", e.picture("ring", FLAT, False, False), [(0, sea, 0), (.25, sea, 1), (.8, "#d8fffb", 1), (1, "#d8fffb", 0)], .75,
                    size=(4.4, 4.4), grow=((0, 1), (1, .16)), at=(0.0, .04 + i * .01, 0.0), start=i * .28)
    notes = e.picture("note", SPRITE, False, True)
    for name, code, start in (("NotesCoral", coral, 0.0), ("NotesSea", sea, .18)):
        e.particles(name, notes, [(0, WHITE, 1), (.25, code, 1), (.8, code, 1), (1, code, 0)], 1.05, 3, (.42, .6), ((0, 0), (.2, 1.1), (.3, 1), (1, .9)),
                    (0.0, 1.1, 0.0), start, spread_out=.4, spread=35, speed=(.9, 1.4), area=("ring", .75, .6, .3), turn=(-14, 14))
    e.particles("Drops", e.ball(), [(0, "#c9fffb", 1), (1, "#1f9fc4", 1)], .85, 14, (.10, .2), ((0, 1), (.7, 1), (1, 0)), (0.0, .15, 0.0), .85,
                spread=35, speed=(2.6, 3.9), gravity=-8.5, area=("ring", .5, .35, .05), uneven=.2)
    ground_ring(e, "Ring", "#d8fffb", 2.6, .5, start=.87)
    e.particles("Bubbles", e.picture("bubble", SPRITE, False, True), [(0, "#e3fffd", 1), (.85, sea, 1), (1, WHITE, 0)], .85, 12, (.18, .36),
                ((0, .2), (.4, .9), (.9, 1), (1, 1)), (0.0, .3, 0.0), .2, spread_out=.3, spread=10, speed=(.9, 1.5), area=("ring", .8, .55, .3), uneven=.25)
    e.save()


def dice_roll():
    e = Effect("dice_roll", 1.5)
    # The die needs 0.9 s to land here, so everything waits for it.
    ground_ring(e, "Ring", CREAM, 2.6, .4, start=.9)
    smoke(e, "Dust", ("#fff3d6", "#d9c39a"), 12, (.18, .34), .55, (.7, 1.2), start=.88, area=("ring", .75, .65, .05), at=(0.0, .08, 0.0))
    e.save()


def commander_oracle():
    e = Effect("commander_oracle", 1.6, .45)
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, WHITE, 0), (.12, GOLD, 1), (.7, GOLD, 1), (1, ORANGE, 0)], 1.4,
                size=(3.0, 3.0), grow=((0, .4), (.3, 1), (1, 1)), at=(0.0, .04, 0.0), spin=-220, flat=True)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, RUNE, 0), (.35, RUNE, .7), (.6, RUNE, .5), (1, RUNE, 0)], 1.3,
                size=(3.2, 3.2), grow=((0, .5), (.35, 1), (1, 1)), at=(0.0, .02, 0.0))
    e.particles("Eye", e.picture("eye", SPRITE, False, True), [(0, WHITE, 1), (.8, WHITE, 1), (1, WHITE, 0)], 1.15, size=(1.5, 1.5),
                grow=((0, 0), (.14, 1.0), (.24, .88), (.8, .9), (1, 1.0)), at=(0.0, 1.75, 0.0), start=.35)
    flash(e, RUNE, 3.0, .4, start=.42, height=1.75)
    ground_ring(e, "Ring", RUNE, 4.0, .6, start=.45)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .8, 20, (.3, .55), POP, (0.0, .1, 0.0), .1,
                spread_out=.4, spread=5, speed=(1.4, 2.6), area=("ring", 1.1, .9, .2), uneven=.3)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .8, 8, (.2, .34), POP, (0.0, 1.75, 0.0), .45,
                spread=180, speed=(1.8, 2.8), damping=1.8, spin=220, turn=(0, 360))
    e.save()



def part(e, name, mesh, parent=".", at=(0.0, 0.0, 0.0), size=1.0):
    e.add(name, "MeshInstance3D", parent, cast_shadow=0, mesh=mesh,
          transform=f"Transform3D({size:.4g}, 0, 0, 0, {size:.4g}, 0, 0, 0, {size:.4g}, {at[0]:.4g}, {at[1]:.4g}, {at[2]:.4g})")


def pulse(e, node, low, high):
    """Breathes once in a round of a loop."""
    e.track(node, "scale", [(0, (low,) * 3), (e.length / 2, (high,) * 3), (e.length, (low,) * 3)])


# Loops are plain meshes moved by one animation, because several of them can be on the board at once.

def status_stunned():
    e = Effect("status_stunned", 2.4, loop=True)
    part(e, "Ring", e.picture("band", FLAT, False, False, (STUN, 1)), at=(0.0, .05, 0.0), size=1.36)
    e.add("Stars", "Node3D", transform="Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 1.42, 0)")
    star = e.picture("star", SPRITE, False, False, (STUN, 1))
    for i in range(3):
        a = 2 * math.pi * i / 3
        part(e, f"Star{i}", star, "Stars", (.44 * math.sin(a), .05 * (i - 1), .44 * math.cos(a)), .36)
    e.track("Stars", "rotation", [(0, (0.0, 0.0, 0.0)), (2.4, (0.0, 2 * math.pi, 0.0))])
    e.save()


def status_shield():
    e = Effect("status_shield", 2.0, loop=True)
    part(e, "Ring", e.picture("band", FLAT, False, False, (SHIELD, 1)), at=(0.0, .05, 0.0), size=1.36)
    part(e, "Ball", e.picture("shield", SPRITE, False, True, (SHIELD, .9)), at=(0.0, .68, 0.0), size=1.62)
    pulse(e, "Ball", 1.58, 1.68)
    e.save()


def status_bleeding():
    e = Effect("status_bleeding", 1.8, loop=True)
    # No ring: a red ring already means a pawn that can be aimed at.
    part(e, "Glow", e.picture("glow", FLAT, False, False, ("#a3122a", 1)), at=(0.0, .05, 0.0), size=2.8)
    part(e, "Beam", e.picture("beam", BEAM, True, False, (RAGE, .5)), at=(0.0, .02, 0.0), size=1.6)
    pulse(e, "Beam", 1.45, 1.75)
    drop, count, steps = e.picture("drop", SPRITE, False, False, (RAGE, 1)), 6, 12
    for i in range(count):
        a, way = 2 * math.pi * i * 2 / count + i, []
        part(e, f"Drop{i}", drop, size=.3)
        for step in range(steps + 1):  # each one falls once in a loop, faster and faster, and starts again while it is too small to be seen
            phase = (step / steps + round(i * steps / count) / steps) % 1
            way.append((1.8 * step / steps, phase))
        e.track(f"Drop{i}", "position", [(t, (.54 * math.sin(a), 1.2 - 1.1 * p * p, .54 * math.cos(a))) for t, p in way])
        e.track(f"Drop{i}", "scale", [(t, (max(.01, math.sin(math.pi * p)) * (.26 + .05 * (i % 3)),) * 3) for t, p in way])
    e.save()


def status_poison():
    e = Effect("status_poison", 2.4, loop=True)
    # No ring: a green ring already means a pawn that can move.
    part(e, "Glow", e.picture("glow", FLAT, False, False, ("#1f9a35", 1)), at=(0.0, .05, 0.0), size=3.0)
    part(e, "Beam", e.picture("beam", BEAM, True, False, (POISON, .8)), at=(0.0, .02, 0.0), size=1.7)
    pulse(e, "Beam", 1.6, 1.9)
    bubble, count, steps = e.picture("bubble", SPRITE, False, True, (POISON, 1)), 6, 12
    for i in range(count):
        a, way = 2 * math.pi * i * 2 / count + i, []
        part(e, f"Bubble{i}", bubble, size=.3)
        for step in range(steps + 1):  # each one rises once in a loop, and starts again while it is too small to be seen
            phase = (step / steps + round(i * steps / count) / steps) % 1
            way.append((2.4 * step / steps, phase))
        e.track(f"Bubble{i}", "position", [(t, (.52 * math.sin(a), .1 + 1.35 * p, .52 * math.cos(a))) for t, p in way])
        e.track(f"Bubble{i}", "scale", [(t, (max(.01, math.sin(math.pi * p)) * (.24 + .05 * (i % 3)),) * 3) for t, p in way])
    e.save()


def ability_rage():
    e = Effect("ability_rage", 1.5, .3)
    e.particles("Burst", e.picture("rage", FLAT, False, False), [(0, WHITE, 1), (.3, RAGE, 1), (.8, "#a3122a", 1), (1, "#a3122a", 0)], .7, size=(3.2, 3.2),
                grow=((0, .2), (.35, 1), (1, 1.1)), at=(0.0, .05, 0.0), start=.25, spin=70, flat=True)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, RAGE, 0), (.25, RAGE, .8), (.7, RAGE, .5), (1, RAGE, 0)], 1.1, size=(2.6, 2.6),
                grow=((0, .4), (.3, 1), (1, 1)), at=(0.0, .02, 0.0))
    flash(e, RAGE, 3.0, .35, start=.27, height=.9)
    e.particles("Impact", e.picture("impact", SPRITE, False, False), [(0, WHITE, 1), (.35, "#ff9d3b", 1), (1, RAGE, 1)], .4, size=(2.5, 2.5),
                grow=((0, .3), (.3, 1), (.6, .95), (1, 0)), at=(0.0, .85, 0.0), start=.27, turn=(-15, 15))
    e.particles("Embers", e.picture("sparkle", SPRITE, True, True), FADE(CREAM, RAGE), .8, 16, (.25, .45), POP, (0.0, .15, 0.0), .1, spread_out=.4,
                spread=12, speed=(1.8, 3.0), area=("ring", .6, .45, .1), uneven=.3)
    smoke(e, "Smoke", ("#c22b36", "#6d1a30", "#33132a"), 10, (.2, .38), .8, (1.0, 1.7), start=.3, area=("ring", .5, .4, .1))
    e.save()


def ability_snowball():
    e = Effect("ability_snowball", 1.6, .35, "target")
    # The snowball flies in along a low arc and bursts on the pawn.
    snow, ice = "#ffffff", "#9adcff"
    ball = e.solid("SphereMesh", "#f4faff", radius=.21, height=.42, radial_segments=12, rings=7)
    part(e, "Ball", ball)
    path = [(t * .35, (-2.6 * (1 - t), .8 + 1.0 * math.sin(math.pi * (.35 + .65 * t)), 1.2 * (1 - t))) for t in (i / 6 for i in range(7))]
    e.track("Ball", "position", path)
    e.track("Ball", "visible", [(0, "true"), (.35, "false")], steps=True)
    e.particles("Splash", e.picture("impact", SPRITE, False, True), [(0, snow, 1), (.5, ice, 1), (1, "#58b4ef", 1)], .35, size=(1.8, 1.8),
                grow=((0, .3), (.3, 1), (.6, .9), (1, 0)), at=(0.0, .85, 0.0), start=.35, turn=(-30, 30))
    ground_ring(e, "Ring", ice, 2.6, .5, start=.37)
    e.particles("Lumps", e.ball(), [(0, snow, 1), (1, "#c5e6fb", 1)], .75, 14, (.10, .22), ((0, 1), (.7, 1), (1, 0)), (0.0, .85, 0.0), .35, spread=80,
                speed=(1.8, 3.2), gravity=-7.5, uneven=.2)
    smoke(e, "Powder", (snow, "#d8effd", "#a7d3f0"), 9, (.24, .42), .8, (.5, 1.0), start=.37, area=("ball", .3), rise=.2, at=(0.0, .7, 0.0))
    e.particles("Flakes", e.picture("snowflake", SPRITE, False, True), [(0, snow, 1), (.7, ice, 1), (1, ice, 0)], 1.1, 8, (.22, .38),
                ((0, .2), (.2, 1), (1, .9)), (0.0, 1.2, 0.0), .4, spread=180, speed=(1.2, 2.0), gravity=-.8, damping=1.4, spin=60, turn=(0, 60), uneven=.0)
    e.save()


def ability_rebirth():
    e = Effect("ability_rebirth", 1.3, .7)
    fire = [(0, WHITE, 1), (.6, WHITE, 1), (1, "#d86a5a", 1)]
    # Flames on the start tile. The pawn appears in them, just before they go out, and a ring spreads under it.
    e.particles("Flames", e.picture("flame", SPRITE, False, False), fire, .8, 8, (.75, 1.05), POP, (0.0, .38, 0.0), .1, spread_out=.5, spread=6,
                speed=(.5, 1.0), area=("ring", .55, .4, .05), uneven=.2, turn=(-8, 8))
    ground_ring(e, "Ring", GOLD, 3.0, .55, start=.7)
    e.save()


def ability_brew():
    e = Effect("ability_brew", 1.7, .65)
    ground_ring(e, "RingStart", RENEWAL, 2.0, .45)
    # One of three potions is drawn: three bottles circle over the pawn and burst together.
    e.add("Bottles", "Node3D")
    for i, code in enumerate((SPEED, SHIELD, RENEWAL)):
        a = 2 * math.pi * i / 3
        part(e, f"Bottle{i}", e.picture("flask", SPRITE, False, True, (code, 1)), "Bottles", (.62 * math.sin(a), 0.0, .62 * math.cos(a)), .62)
    e.track("Bottles", "rotation", [(0, (0.0, 0.0, 0.0)), (.65, (0.0, 7.4, 0.0))])
    e.track("Bottles", "position", [(0, (0.0, .9, 0.0)), (.3, (0.0, 1.75, 0.0)), (.65, (0.0, 1.8, 0.0))])
    e.track("Bottles", "scale", [(0, (.2, .2, .2)), (.2, (1.0, 1.0, 1.0)), (.5, (.9, .9, .9)), (.65, (.1, .1, .1))])
    e.track("Bottles", "visible", [(0, "true"), (.65, "false")], steps=True)
    flash(e, "#d9c6ff", 2.8, .35, start=.62, height=1.75)
    for name, code in (("BubblesWhite", SPEED), ("BubblesBlue", SHIELD), ("BubblesViolet", RENEWAL)):
        e.particles(name, e.picture("bubble", SPRITE, False, True), [(0, WHITE, 1), (.3, code, 1), (.85, code, 1), (1, code, 0)], .85, 5, (.2, .4),
                    ((0, .2), (.4, .9), (1, 1)), (0.0, 1.6, 0.0), .65, spread=110, speed=(1.0, 2.0), damping=1.2, uneven=.0)
    ground_ring(e, "Ring", "#d9c6ff", 3.0, .5, start=.68)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, "#c9b0ff"), .7, 12, (.3, .5), POP, (0.0, 1.5, 0.0), .66, spread=180,
                speed=(1.2, 2.2), damping=1.5, uneven=.2)
    e.save()


def ability_ancestral_spirits():
    e = Effect("ability_ancestral_spirits", 1.6, .55)
    # Spirits rise around the Shaman, wind together above him and leave speed behind.
    ground_ring(e, "RingStart", RUNE, 2.2, .5)
    e.add("Spirits", "Node3D")
    ghost = e.solid("SphereMesh", "#c9fff6", radius=.13, height=.34, radial_segments=10, rings=6)
    for i in range(3):
        a = 2 * math.pi * i / 3
        part(e, f"Spirit{i}", ghost, "Spirits", (.66 * math.sin(a), 0.0, .66 * math.cos(a)))
    e.track("Spirits", "rotation", [(0, (0.0, 0.0, 0.0)), (.55, (0.0, 5.6, 0.0))])
    e.track("Spirits", "position", [(0, (0.0, .1, 0.0)), (.55, (0.0, 1.75, 0.0))])
    e.track("Spirits", "scale", [(0, (.3, .3, .3)), (.15, (1.0, 1.0, 1.0)), (.4, (.9, .9, .9)), (.55, (.1, .4, .1))])
    e.track("Spirits", "visible", [(0, "true"), (.55, "false")], steps=True)
    flash(e, RUNE, 2.8, .35, start=.52, height=1.75)
    ground_ring(e, "Ring", SPEED, 3.0, .5, start=.58)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, RUNE), .8, 14, (.3, .5), POP, (0.0, 1.6, 0.0), .55, spread=180,
                speed=(1.2, 2.4), damping=1.5, uneven=.2)
    e.save()


def ability_turn_back_time():
    e = Effect("ability_turn_back_time", 1.6, .6, "target")
    # A dial opens under the pawn, and its hands run backwards before the pawn does.
    part(e, "Dial", e.picture("clock", FLAT, False, False, (GOLD, 1)), at=(0.0, .05, 0.0), size=2.3)
    e.track("Dial", "scale", [(0, (.2, .2, .2)), (.18, (2.45,) * 3), (.26, (2.3,) * 3), (.95, (2.3,) * 3), (1.2, (.1, .1, .1))])
    for name, length, width, turn in (("Minutes", .92, .12, 4 * math.pi), ("Hours", .70, .16, math.pi)):
        e.add(name, "Node3D")
        hand = e.solid("BoxMesh", VIOLET_DARK, size=(width, .03, length))
        e.add("Hand", "MeshInstance3D", name, cast_shadow=0, mesh=hand, transform=f"Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0.09, {-length / 2:.4g})")
        e.track(name, "rotation", [(0, (0.0, 0.0, 0.0)), (.95, (0.0, turn, 0.0), .7)])
        e.track(name, "scale", [(0, (.1, 1.0, .1)), (.18, (1.0, 1.0, 1.0)), (.95, (1.0, 1.0, 1.0)), (1.2, (.1, 1.0, .1))])
        e.track(name, "visible", [(0, "true"), (1.2, "false")], steps=True)
    e.track("Dial", "visible", [(0, "true"), (1.2, "false")], steps=True)
    flash(e, "#c9b0ff", 2.8, .4, start=.55)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .8, 14, (.3, .5), POP, (0.0, .15, 0.0), .3, spread_out=.5,
                spread=10, speed=(1.0, 1.9), area=("ring", 1.0, .8, .1), uneven=.2)
    e.save()


def ability_rune_of_protection():
    e = Effect("ability_rune_of_protection", 1.5, .45, "target")
    # Signs gather under the pawn and light it up.
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, WHITE, 0), (.2, SHIELD, 1), (.7, SHIELD, 1), (1, RUNE_DARK, 0)], 1.1, size=(2.4, 2.4),
                grow=((0, 1.3), (.4, .8), (1, .45)), at=(0.0, .07, 0.0), spin=-140, flat=True)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, SHIELD, 0), (.3, SHIELD, .8), (.7, SHIELD, .5), (1, SHIELD, 0)], .9, size=(2.4, 2.4),
                grow=((0, .5), (.35, 1), (1, .9)), at=(0.0, .02, 0.0), start=.4)
    flash(e, SHIELD, 2.4, .35, start=.42, height=.3)
    ground_ring(e, "Ring", SHIELD, 2.8, .5, start=.45)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, SHIELD), .8, 12, (.28, .45), POP, (0.0, .1, 0.0), .45, spread_out=.8,
                spread=12, speed=(1.4, 2.4), area=("ring", .55, .4, .05), uneven=.2)
    e.save()


def ability_cannonball():
    e = Effect("ability_cannonball", 1.6, .35, "target")
    # The ball flies in almost straight, with smoke behind it, and bursts on the pawn.
    iron, fire = "#2c2c3c", "#ffb23a"
    part(e, "Ball", e.solid("SphereMesh", iron, .3, radius=.2, height=.4, radial_segments=14, rings=8))
    path = [(t * .35, (-3.0 * (1 - t), .75 + .45 * math.sin(math.pi * t), 1.0 * (1 - t))) for t in (i / 6 for i in range(7))]
    e.track("Ball", "position", path)
    e.track("Ball", "visible", [(0, "true"), (.35, "false")], steps=True)
    for i, (_, at) in enumerate(path[1:5]):
        e.particles(f"Trail{i}", e.ball(), [(0, "#f1ecf7", 1), (1, "#a49bb8", 1)], .6, size=(.30 - .03 * i,) * 2, grow=POP, at=at, start=path[i + 1][0], speed=(.2, .2))
    flash(e, fire, 2.6, .3, start=.35)
    e.particles("Impact", e.picture("impact", SPRITE, False, True), [(0, WHITE, 1), (.35, fire, 1), (1, ORANGE, 1)], .38, size=(2.0, 2.0),
                grow=((0, .3), (.25, 1), (.6, .95), (1, 0)), at=(0.0, .8, 0.0), start=.35, turn=(-20, 20))
    ground_ring(e, "Ring", fire, 3.0, .5, start=.37)
    smoke(e, "Smoke", ("#fff0d8", "#a9a0bd", "#5f5878"), 12, (.28, .50), .9, (.8, 1.6), start=.4, area=("ball", .3), at=(0.0, .5, 0.0))
    e.particles("Splinters", e.solid("BoxMesh", size=(.5, 1.4, .4)), [(0, "#8a5a34", 1), (1, "#5d3a24", 1)], .8, 9, (.08, .15), ((0, 1), (.75, 1), (1, 0)),
                (0.0, .5, 0.0), .36, spread=65, speed=(2.4, 3.8), gravity=-9.0, along=True, area=("ball", .2), uneven=.2)
    e.save()


def ability_grappling_hook():
    e = Effect("ability_grappling_hook", 1.4, .4, "target")
    # The hook drops on its rope, catches the pawn and pulls tight.
    steel = "#e6edf7"
    e.add("Line", "Node3D")
    part(e, "Rope", e.solid("CylinderMesh", "#d9b06a", top_radius=.035, bottom_radius=.035, height=2.2, radial_segments=6, rings=1), "Line", (0.0, 1.45, 0.0))
    part(e, "Hook", e.picture("hook", SPRITE, False, True, (steel, 1)), "Line", (0.0, 0.0, 0.0), .95)
    e.track("Line", "position", [(0, (0.0, 3.2, 0.0)), (.26, (0.0, .95, 0.0), .6), (.34, (0.0, .85, 0.0)), (.42, (0.0, 1.15, 0.0)), (.9, (0.0, 3.6, 0.0), 2.0)])
    e.track("Line", "visible", [(0, "true"), (.9, "false")], steps=True)
    e.particles("Catch", e.picture("impact", SPRITE, False, True), [(0, WHITE, 1), (.4, "#bfe3ff", 1), (1, "#6f8fc4", 1)], .32, size=(1.6, 1.6),
                grow=((0, .3), (.3, 1), (.6, .9), (1, 0)), at=(0.0, .85, 0.0), start=.28, turn=(-30, 30))
    e.particles("Sparks", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .5, 9, (.3, .5), POP, (0.0, .85, 0.0), .28, spread=80,
                speed=(1.8, 3.0), gravity=-3, uneven=.2)
    ground_ring(e, "Ring", "#bfe3ff", 2.5, .45, start=.4)
    smoke(e, "Dust", ("#fff3d6", "#d9c39a"), 10, (.18, .32), .6, (.8, 1.4), start=.4, area=("ring", .4, .35, .05), at=(0.0, .08, 0.0))
    e.save()


def ability_forward_order():
    e = Effect("ability_forward_order", 1.5, .4, "target")
    # Gold arrows shoot up through the pawn, one after another, and leave it light and fast.
    ground_ring(e, "RingStart", GOLD, 2.2, .4)
    for i in range(3):
        start = .08 + i * .16
        part(e, f"Arrow{i}", e.picture("chevron", SPRITE, False, True, (GOLD if i < 2 else WHITE, 1)), at=(0.0, .3, 0.0))
        e.track(f"Arrow{i}", "position", [(0, (0.0, .3, 0.0)), (start, (0.0, .3, 0.0)), (start + .5, (0.0, 2.3, 0.0), .6)])
        e.track(f"Arrow{i}", "scale", [(0, (.2, .2, .2)), (start, (.2, .2, .2)), (start + .14, (1.25, 1.25, 1.25)), (start + .34, (1.25, 1.25, 1.25)), (start + .5, (.1, .1, .1))])
        e.track(f"Arrow{i}", "visible", [(0, "false"), (start, "true"), (start + .5, "false")], steps=True)
    flash(e, GOLD, 2.6, .35, start=.4)
    ground_ring(e, "Ring", SPEED, 3.0, .5, start=.42)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .8, 12, (.28, .45), POP, (0.0, .2, 0.0), .4, spread=14,
                speed=(1.8, 3.0), area=("ring", .5, .3, .05), uneven=.2)
    e.save()


def commander_herald():
    e = Effect("commander_herald", 1.8, .55)
    # Three waves of the horn, then the light in which the next die falls.
    for i in range(3):
        ground_ring(e, f"Wave{i}", (GOLD, "#ffe39a", ORANGE)[i], 3.4 + .8 * i, .6, start=.05 + .22 * i, height=.04 + .01 * i)
    e.particles("Notes", e.picture("note", SPRITE, False, True), [(0, WHITE, 1), (.25, GOLD, 1), (.8, ORANGE, 1), (1, ORANGE, 0)], 1.0, 6, (.4, .58),
                ((0, 0), (.2, 1.1), (.3, 1), (1, .9)), (0.0, 1.1, 0.0), .1, spread_out=.5, spread=40, speed=(1.0, 1.6), area=("ring", .8, .6, .3), turn=(-14, 14))
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, GOLD, 0), (.3, GOLD, .7), (.7, GOLD, .5), (1, GOLD, 0)], 1.2, size=(3.4, 3.4),
                grow=((0, .5), (.35, 1), (1, 1)), at=(0.0, .02, 0.0), start=.4)
    flash(e, GOLD, 3.2, .4, start=.53, height=1.3)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (1, GOLD, 1)], .85, 8, (.22, .36), POP, (0.0, 1.3, 0.0), .55, spread=70,
                speed=(2.0, 3.2), gravity=-3, spin=220, turn=(0, 360))
    e.save()


def dice_lucky():
    e = Effect("dice_lucky", 2.4)
    # Starts together with dice_roll: the die lands at 0.9 s.
    e.particles("Circle", e.picture("magic_circle", FLAT, False, False), [(0, GOLD, 0), (.15, GOLD, 1), (.8, GOLD, 1), (1, ORANGE, 0)], 2.2, size=(3.0, 3.0),
                grow=((0, .3), (.2, 1), (1, 1)), at=(0.0, .04, 0.0), spin=100, flat=True)
    e.particles("Rising", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .8, 20, (.3, .5), POP, (0.0, .1, 0.0), spread_out=.1, spread=5,
                speed=(1.6, 2.8), area=("ring", 1.0, .8, .1), uneven=.2)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, GOLD, 0), (.15, GOLD, .9), (.7, GOLD, .6), (1, ORANGE, 0)], 1.4, size=(3.6, 3.6),
                grow=((0, .3), (.2, 1), (1, .95)), at=(0.0, .02, 0.0), start=.88)
    flash(e, GOLD, 3.6, .4, start=.88, height=.7)
    e.particles("Impact", e.picture("impact", FLAT, False, False), [(0, WHITE, 1), (.4, GOLD, 1), (1, ORANGE, 1)], .5, size=(3.6, 3.6),
                grow=((0, .3), (.3, 1), (.6, .95), (1, 0)), at=(0.0, .07, 0.0), start=.88)
    ground_ring(e, "Ring", GOLD, 4.2, .6, start=.92, height=.06)
    # Six stars, one for each pip.
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (.4, GOLD, 1), (1, ORANGE, 1)], 1.2, 6, (.38, .5), POP, (0.0, 1.0, 0.0), .9,
                spread=55, speed=(2.8, 3.8), gravity=-4, spin=220, turn=(0, 360))
    e.save()


for build in (pawn_move, pawn_capture, pawn_leave_base, confetti, ability_scent, ability_fools_immunity,
              ability_teleport, ability_toxic_shot, ability_place_trap, ability_backstab,
              ability_eternal_flame, ability_soul_harvest, ability_charge, ability_starvation, ability_call_of_the_sea,
              dice_roll, commander_oracle, status_stunned, status_shield, status_bleeding, status_poison, ability_rage, ability_snowball, ability_rebirth, ability_brew,
              ability_ancestral_spirits, ability_turn_back_time, ability_rune_of_protection, ability_cannonball, ability_grappling_hook, ability_forward_order,
              commander_herald, dice_lucky):
    build()
