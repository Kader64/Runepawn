"""Builds the effect scenes. Run build_textures.py first if a texture is missing.

python3 Assets/Effects/Tools/build_effects.py
"""
import math

from scene import BEAM, FLAT, SPRITE, Effect

WHITE, CREAM, GOLD, ORANGE = "#ffffff", "#fff1c9", "#ffc933", "#ff7a1f"
RUNE, RUNE_DARK = "#4ff2dc", "#0f9fa8"
VIOLET, VIOLET_DARK = "#a35bff", "#4d1fb0"
TOXIC, TOXIC_DARK = "#a6f02e", "#2f9a2a"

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


def pawn_enter_home():
    e = Effect("pawn_enter_home", 2.4)
    e.particles("Beam", e.picture("beam", BEAM, True, False), [(0, GOLD, 0), (.2, GOLD, .8), (.7, ORANGE, .55), (1, ORANGE, 0)], 2.0,
                size=(3.2, 3.2), grow=((0, .3), (.21, 1), (1, .9)), at=(0.0, .02, 0.0))
    ground_ring(e, "RingSmall", GOLD, 2.0, .5)
    ground_ring(e, "RingBig", GOLD, 4.0, .7, start=.42)
    flash(e, GOLD, 3.2, .4, start=.42, height=1.0)
    e.particles("Stars", e.picture("star", SPRITE, False, True), [(0, CREAM, 1), (.4, GOLD, 1), (1, ORANGE, 1)], 1.35, 14, (.28, .5), POP,
                (0.0, 1.0, 0.0), .42, spread=42, speed=(3.2, 4.8), gravity=-5.5, spin=240, turn=(0, 360), uneven=.25)
    paper = e.solid("BoxMesh", size=(1.0, .12, .6))
    for name, code in (("Pink", "#ff4f8f"), ("Teal", "#22d3b8"), ("Blue", "#4a8dff")):
        e.particles("Confetti" + name, paper, [(0, code, 1), (1, code, 1)], 1.6, 9, (.10, .16), ((0, 1), (.8, 1), (1, 0)), (0.0, 1.0, 0.0), .42,
                    spread=38, speed=(3.0, 5.2), gravity=-5, damping=1.2, along=True, flat=True, spin=300, turn=(0, 360), uneven=.2)
    e.particles("Sparkles", e.picture("sparkle", SPRITE, True, True), FADE(WHITE, GOLD), .7, 22, (.3, .55), POP, (0.0, .9, 0.0), .5,
                spread_out=.0, speed=(.2, .6), spread=180, area=("ball", .9), uneven=.3)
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


for build in (pawn_move, pawn_capture, pawn_leave_base, pawn_enter_home, ability_scent, ability_fools_immunity,
              ability_teleport, ability_toxic_shot, ability_place_trap, ability_backstab,
              dice_roll, commander_oracle):
    build()
