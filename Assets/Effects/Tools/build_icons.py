"""Draws the ability icons as vector shapes and saves them as 256x256 PNG files.

python3 Assets/Effects/Tools/build_icons.py
"""
import io
import math

import cairosvg
from PIL import Image

from paths import ICONS, save_texture

SIZE = 256
INK = "#23163a"  # the dark outline of every shape


def path(d, fill, line=9, ink=INK, extra=""):
    return f'<path d="{d}" fill="{fill}" stroke="{ink}" stroke-width="{line}" stroke-linejoin="round" stroke-linecap="round" {extra}/>'


def flat(d, fill, opacity=1.0):
    return f'<path d="{d}" fill="{fill}" fill-opacity="{opacity}"/>'


def circle(x, y, r, fill, line=9):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}" stroke="{INK}" stroke-width="{line}"/>'


def move(content, x=0, y=0, turn=0, scale=1.0):
    return f'<g transform="translate({x} {y}) rotate({turn}) scale({scale})">{content}</g>'


def gradient(name, top, bottom):
    return (f'<linearGradient id="{name}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/>'
            f'<stop offset="1" stop-color="{bottom}"/></linearGradient>')


def star(points, outer, inner, turn=0):
    corners = []
    for i in range(points * 2):
        angle = math.radians(turn) + math.pi * i / points
        r = inner if i % 2 else outer
        corners.append(f"{r * math.sin(angle):.1f} {-r * math.cos(angle):.1f}")
    return "M" + "L".join(corners) + "Z"


def medallion(light, dark, symbol):
    """A round stone set in gold. The symbol is drawn around (0, 0)."""
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256">
<defs>
<radialGradient id="stone" cx="0.5" cy="0.34" r="0.72"><stop offset="0" stop-color="{light}"/><stop offset="1" stop-color="{dark}"/></radialGradient>
{gradient("gold", "#ffe089", "#c97a1c")}{gradient("goldDark", "#a85d14", "#f3bb4a")}{gradient("steel", "#f4f8ff", "#8f9cc0")}
{gradient("bone", "#fffaf0", "#e3cfa6")}{gradient("wood", "#b8703a", "#7a4221")}{gradient("poison", "#e2ff7a", "#58c21e")}
{gradient("glow", "#d9fff8", "#2ed8c0")}{gradient("pink", "#ff77b6", "#d3246f")}{gradient("teal", "#4fe0c0", "#13907f")}
{gradient("fire", "#ff9a2e", "#e2331f")}{gradient("ash", "#b3a4b8", "#6b5a78")}{gradient("coral", "#ffd0c4", "#ff6f61")}
</defs>
<circle cx="128" cy="128" r="122" fill="{INK}"/>
<circle cx="128" cy="128" r="114" fill="url(#gold)"/>
<circle cx="128" cy="128" r="102" fill="url(#goldDark)"/>
<circle cx="128" cy="128" r="96" fill="{INK}"/>
<circle cx="128" cy="128" r="91" fill="url(#stone)"/>
<ellipse cx="128" cy="76" rx="62" ry="28" fill="#ffffff" fill-opacity="0.13"/>
{move(symbol, 128, 128)}
</svg>'''


def scent():
    pad = "M0 -4C22 -4 34 14 42 30C52 50 36 64 18 58C8 55 -8 55 -18 58C-36 64 -52 50 -42 30C-34 14 -22 -4 0 -4Z"
    toe = "M0 -21C11 -21 14 -6 12 5C10 16 -10 16 -12 5C-14 -6 -11 -21 0 -21Z"
    toes = "".join(move(path(toe, "url(#bone)", 8), x, y, turn) for x, y, turn in ((-49, 0, -28), (-19, -26, -9), (19, -26, 9), (49, 0, 28)))
    wisp = "M0 26C-12 14 12 4 0 -8C-9 -17 4 -24 4 -30"
    wisps = "".join(move(f'<path d="{wisp}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round"/>', x, y, 0, s)
                    for x, y, s in ((-34, -52, .8), (0, -60, .9), (34, -52, .8)) for c, w in ((INK, 17), ("#ffe45e", 8)))
    return move(path(pad, "url(#bone)") + toes, 0, 14) + wisps


def fools_immunity():
    outline = "M0 -44C18 -34 38 -32 54 -34C56 14 40 50 0 72C-40 50 -56 14 -54 -34C-38 -32 -18 -34 0 -44Z"
    left = "M0 -44C-18 -34 -38 -32 -54 -34C-55 -14 -53 2 -47 16L0 16Z"
    right = "M0 72C40 50 45 30 47 16L0 16Z"
    shield = path(outline, "url(#teal)", 18) + flat(outline, "url(#teal)") + flat(left, "url(#pink)") + flat(right, "url(#pink)")
    shield += path(outline, "none", 9, "#ffe089") + path(star(4, 34, 15), "url(#bone)", 8, extra='transform="translate(0 14)"')
    horn = "M2 0C6 -34 34 -46 58 -28C68 -20 70 -8 68 4C54 -12 42 -8 38 10Z"
    cap = move(path(horn, "url(#teal)", 8), 0, -30) + f'<g transform="translate(0 -30) scale(-1 1)">{path(horn, "url(#pink)", 8)}</g>'
    middle = path("M-19 -28C-18 -56 -8 -72 0 -78C8 -72 18 -56 19 -28Z", "url(#gold)", 8)
    band = path("M-42 -20C-20 -30 20 -30 42 -20L40 -34C20 -44 -20 -44 -40 -34Z", "url(#gold)", 8)
    bells = circle(-68, -22, 9, "url(#gold)", 7) + circle(68, -22, 9, "url(#gold)", 7)
    return move(shield, 0, 8, 0, .92) + move(cap + middle + band + bells, 0, 0)


def teleport():
    arc = "M-58 14A60 60 0 0 1 34 -49L43 -64L66 -22L18 -21L25 -34A43 43 0 0 0 -40 10Z"
    arrows = path(arc, "url(#glow)", 7) + move(path(arc, "url(#gold)", 7), 0, 0, 180)
    return move(arrows + path(star(4, 38, 13), "#ffffff", 9), scale=1.08)


def toxic_shot():
    tail = path("M-8 40L-26 58L-26 88L0 70L26 88L26 58L8 40Z", "url(#pink)", 9)
    shaft = path("M-8 -6L8 -6L8 60L-8 60Z", "url(#wood)", 9)
    flask = path("M-23 -6C-28 12 -16 28 0 28C16 28 28 12 23 -6L12 -32L-12 -32Z", "url(#poison)", 9)
    shine = flat("M-12 -6C-14 2 -10 10 -5 13L-3 -10Z", "#ffffff", .6)
    needle = path("M-9 -30L9 -30L0 -84Z", "url(#steel)", 9)
    drop = "M0 -20C8 -8 13 -1 13 7A13 13 0 0 1 -13 7C-13 -1 -8 -8 0 -20Z"
    drops = move(path(drop, "url(#poison)", 8), 46, 14, 0, 1.25) + move(path(drop, "url(#poison)", 8), 26, 52, 0, .95)
    return drops + move(tail + shaft + needle + flask + shine, -2, 0, 45, 1.0)


def place_trap():
    def jaw(side):
        teeth = []
        for i in range(4):
            angle = math.radians(27 + i * 42)
            x, y = 62 * math.cos(angle), -62 * math.sin(angle)
            teeth.append(move(path("M-19 -10L19 -10L0 40Z", "#fff6e2", 5), f"{x:.1f}", f"{y:.1f}", 90 - math.degrees(angle)))
        band = path("M-76 4A76 76 0 0 1 76 4L58 4A58 58 0 0 0 -58 4Z", "url(#steel)", 9)
        return f'<g transform="scale(1 {side})">{"".join(teeth)}{band}</g>'

    hinges = circle(-68, 6, 13, "url(#gold)") + circle(68, 6, 13, "url(#gold)")
    return move(jaw(-.62), 0, 20) + move(jaw(.98), 0, 8) + move(hinges, 0, 6)


def backstab():
    slash = path("M-66 44C-74 -22 -20 -74 50 -66C-4 -54 -38 -14 -44 42C-46 58 -62 60 -66 44Z", "url(#glow)", 9)
    blade = path("M-15 18L-15 -48L0 -82L15 -48L15 18Z", "url(#steel)", 9) + flat("M0 -72L0 14L-10 14L-10 -46Z", "#ffffff", .7)
    guard = path("M-36 14C-20 22 20 22 36 14L36 30C20 36 -20 36 -36 30Z", "url(#gold)", 9)
    grip = path("M-9 34L9 34L9 62L-9 62Z", "url(#wood)", 9) + circle(0, 70, 12, "url(#gold)")
    return slash + move(blade + guard + grip, 12, 10, 45, .92)


def eternal_flame():
    flame = "M4 -84C10 -56 50 -36 52 12C53 48 28 70 0 70C-28 70 -53 48 -52 12C-51 -8 -40 -22 -32 -40C-28 -28 -24 -22 -16 -20C-18 -44 -10 -66 4 -84Z"
    middle = "M2 -38C8 -18 34 -6 34 24C34 48 18 62 0 62C-18 62 -34 48 -34 24C-34 10 -26 2 -20 -8C-16 0 -12 4 -6 4C-8 -12 -4 -26 2 -38Z"
    heart = "M0 8C4 20 17 26 17 40C17 53 9 60 0 60C-9 60 -17 53 -17 40C-17 26 -4 20 0 8Z"
    small = "M0 -34C4 -18 19 -8 19 10C19 25 10 32 0 32C-10 32 -19 25 -19 10C-19 -8 -4 -18 0 -34Z"
    sides = "".join(move(path(small, "url(#fire)", 8) + move(flat(small, "#ffe45e"), 0, 12, 0, .5), x, 36, turn) for x, turn in ((-58, -14), (58, 14)))
    return move(sides + path(flame, "url(#fire)") + flat(middle, "#ffb02e") + flat(heart, "#fff3b0"), 0, 4, 0, .94)


def soul_harvest():
    blade = path("M-22 -66C24 -88 72 -58 74 6C54 -26 22 -42 -18 -38Z", "url(#steel)", 9) + flat("M-14 -60C20 -72 50 -56 62 -28C38 -52 14 -58 -15 -52Z", "#ffffff", .75)
    pole = path("M-26 -76L-12 -76L-12 82L-26 82Z", "url(#wood)", 9) + path("M-31 -68L-7 -68L-7 -36L-31 -36Z", "url(#gold)", 8)
    soul = path("M-30 4A30 30 0 0 1 30 4C30 34 14 48 -20 66C-10 50 -14 42 -20 34C-27 26 -30 16 -30 4Z", "url(#glow)", 9)
    eyes = "".join(f'<ellipse cx="{x}" cy="4" rx="6" ry="9" fill="{INK}"/>' for x in (-11, 11))
    little = path("M-13 0A13 13 0 0 1 13 0C13 14 4 22 -12 28C-7 18 -13 12 -13 0Z", "url(#glow)", 7)
    return move(move(pole + blade, -14, 0, -14) + move(soul + eyes, 28, 12, -8, 1.05) + move(little, -50, 30), 0, 0, 0, .92)


def charge():
    shoe = "M-34 62C-62 28 -66 -14 -44 -42C-20 -70 20 -70 44 -42C66 -14 62 28 34 62L10 54C34 24 38 -4 24 -22C12 -36 -12 -36 -24 -22C-38 -4 -34 24 -10 54Z"
    holes = "".join(f'<circle cx="{x}" cy="{y}" r="5" fill="{INK}"/>' for x, y in ((-42, 22), (-43, -8), (-27, -36), (27, -36), (43, -8), (42, 22)))
    lance = path("M-8 72L8 72L8 34L-8 34Z", "url(#wood)", 8) + path("M-15 26L15 26L0 -84Z", "url(#bone)", 9)
    lance += path("M-28 44C-20 36 -17 28 -16 16L16 16C17 28 20 36 28 44Z", "url(#coral)", 8)
    stripes = flat("M-11 6L10 -12L7 -27L-8 -13Z", "#e23b4e") + flat("M-6 -29L5 -39L2 -54L-3 -49Z", "#e23b4e")
    return move(path(shoe, "url(#gold)") + holes, 0, 2, 0, 1.02) + move(lance + stripes, 2, -2, 45, .94)


def starvation():
    grain = "M0 -19C12 -8 12 8 0 19C-12 8 -12 -8 0 -19Z"

    def ear(fill, count):
        grains = "".join(move(path(grain, fill, 7), side * 14, -8 - i * 21, side * 28) for i in range(count) for side in (-1, 1))
        return grains + move(path(grain, fill, 7), 0, -14 - count * 21)

    def stalk(d):
        return "".join(f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
                       for c, w in ((INK, 20), ("#d49a35", 8)))

    # One half still stands, the other one is broken and grey.
    whole = stalk("M-26 74C-26 50 -28 30 -30 6") + move(ear("url(#gold)", 3), -30, 6, -6)
    broken = stalk("M6 74C8 40 12 6 20 -22L44 -6") + move(ear("url(#ash)", 2), 42, -8, 160, .95)
    fallen = move(path(grain, "url(#ash)", 7), 24, 68, 70, .8)
    return move(whole + broken + fallen, 2, 4, 0, .9)


def call_of_the_sea():
    wave = "M-78 40C-72 -20 -40 -62 6 -62C40 -62 62 -40 60 -14C58 6 38 16 24 6C16 0 16 -12 26 -16C14 -28 -10 -20 -16 4C-22 30 0 46 34 42C52 40 66 34 78 26C70 56 40 76 0 76C-36 76 -66 64 -78 40Z"
    foam = "M-62 26C-56 -14 -32 -48 6 -50C28 -51 46 -40 48 -22C36 -38 14 -40 -6 -30C-32 -16 -36 14 -28 40C-42 38 -54 34 -62 26Z"
    line = '<path d="M-44 56C-20 66 20 66 46 54" fill="none" stroke="#d9fff8" stroke-width="7" stroke-linecap="round"/>'
    note = path("M-6 -34L30 -42L30 14A13 11 0 1 1 18 4L18 -20L6 -17L6 22A13 11 0 1 1 -6 12Z", "url(#coral)", 8)
    return move(path(wave, "url(#teal)") + flat(foam, "url(#glow)") + line, -4, 10, 0, .86) + move(note, 32, -34, 8, .88)


ABILITIES = {
    "scent": ("#ff9d3c", "#b8391a", scent),
    "fools_immunity": ("#8f6be0", "#43258c", fools_immunity),
    "teleport": ("#a06bff", "#4a1fa8", teleport),
    "toxic_shot": ("#3fae6a", "#12543f", toxic_shot),
    "place_trap": ("#e2694a", "#7d2433", place_trap),
    "backstab": ("#5b62b8", "#262357", backstab),
    "eternal_flame": ("#8a3a5c", "#32122f", eternal_flame),
    "soul_harvest": ("#3a7f96", "#142c4c", soul_harvest),
    "charge": ("#6a9cf0", "#26469c", charge),
    "starvation": ("#8f9a4a", "#3c4420", starvation),
    "call_of_the_sea": ("#3f7fe0", "#152f7c", call_of_the_sea),
}


def main():
    for name, (light, dark, symbol) in ABILITIES.items():
        png = cairosvg.svg2png(medallion(light, dark, symbol()).encode(), output_width=SIZE * 4, output_height=SIZE * 4)
        image = Image.open(io.BytesIO(png)).convert("RGBA").resize((SIZE, SIZE), Image.LANCZOS)
        save_texture(image, ICONS / f"ability_{name}.png")


main()
