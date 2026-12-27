"""The inside of the tower in which the shop is: its wall, its windows and the gift."""
import math

import backgrounds
from shapes import OUTLINE

W = 1080
WALL_HEIGHT, COURSE = 600, 150
STONE, STONE_LIGHT, JOINT, EDGE_LIGHT = "#2f6468", "#3a7476", "#1d4549", "#5a9a96"
SAND, SAND_DARK, WOOD = "#c9a878", "#8f6c48", "#8a4d2b"
WINDOWS = [(68, 240, 40), (380, 320, 0), (772, 240, 40)]  # left edge, width, distance from the top
WINDOWS_HEIGHT, WINDOW_BOTTOM, SILL = 398, 360, (24, 354, 1032, 44)


def wall():
    """Returns (body, defs). Courses of stones that are higher in the middle, as in a round tower. The next picture starts where this one ends."""
    def high(x):
        return -26 * (1 - ((x - W / 2) / (W / 2)) ** 2)

    body = f'<rect width="{W}" height="{WALL_HEIGHT}" fill="{STONE}"/>'
    for course in range(-1, WALL_HEIGHT // COURSE + 1):
        row, y = course % (WALL_HEIGHT // COURSE), course * COURSE + 30
        x, index = -90 if row % 2 else -190, 0
        while x < W:
            width = (230, 290, 250, 270, 240, 280)[(row * 2 + index) % 6]
            shade = (row * 7 + index * 5) % 9
            index += 1
            if shade < 4:
                tops = [(px, high(px)) for px in (x + 5, x + width / 2, x + width - 5)]
                points = [(px, y + 6 + h) for px, h in tops] + [(px, y + COURSE - 6 + h) for px, h in reversed(tops)]
                body += '<path d="M' + "L".join(f"{px:.0f} {py:.0f}" for px, py in points) + f'Z" fill="{STONE_LIGHT}" fill-opacity="{.35 + .18 * shade:.2f}"/>'
            if x > 0:
                body += f'<path d="M{x} {y + high(x):.0f}V{y + COURSE + high(x):.0f}" stroke="{JOINT}" stroke-width="9"/>'
            x += width
        for drop, color, thickness, opacity in [(0, JOINT, 9, 1), (8, EDGE_LIGHT, 4, .45)]:
            end = y + COURSE + drop
            body += f'<path d="M0 {end}Q540 {end - 52} {W} {end}" fill="none" stroke="{color}" stroke-width="{thickness}" stroke-opacity="{opacity}"/>'
    shade = [(0, OUTLINE, .62), (.22, OUTLINE, .12), (.5, "#ffb36b", .07), (.78, OUTLINE, .12), (1, OUTLINE, .62)]
    defs = '<linearGradient id="round">' + "".join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o, c, a in shade) + "</linearGradient>"
    return body + f'<rect width="{W}" height="{WALL_HEIGHT}" fill="url(#round)"/>', defs


def _arch(x, y, w, h):
    r = w / 2
    return f"M{x} {y + h}V{y + r}A{r} {r} 0 0 1 {x + w} {y + r}V{y + h}Z"


def windows():
    """Returns (body, defs). The view is the background of the menu, one picture seen through all openings."""
    top = 40
    places = [(x, y + top, w, WINDOW_BOTTOM - y - top) for x, w, y in WINDOWS]
    view, defs = backgrounds.menu_parts()
    defs += '<clipPath id="openings"><path d="' + "".join(_arch(*place) for place in places) + '"/></clipPath>'
    body = "".join(f'<path d="{_arch(x - 34, y - 34, w + 68, h + 34)}" fill="{SAND_DARK}" stroke="{OUTLINE}" stroke-width="10" stroke-linejoin="round"/>' for x, y, w, h in places)
    for x, y, w, h in places:
        r = w / 2
        middle, spring = x + r, y + r
        body += f'<path d="{_arch(x - 28, y - 28, w + 56, h + 28)}" fill="{SAND}"/>'
        joints = "".join("M{:.0f} {:.0f}L{:.0f} {:.0f}".format(*(v for d in (r, r + 28) for v in (middle + d * math.cos(a), spring - d * math.sin(a))))
                         for a in (math.pi * i / 8 for i in range(1, 8)))
        joints += "".join(f"M{x - 28} {j}H{x}M{x + w} {j}H{x + w + 28}" for j in range(int(spring), WINDOW_BOTTOM, 120))
        body += f'<path d="{joints}" stroke="{SAND_DARK}" stroke-width="6"/>'
    body += f'<g clip-path="url(#openings)"><g transform="translate(0 {top - 800})">{view}</g></g>'
    for x, y, w, h in places:
        bars = f"M{x + w / 2} {y}V{WINDOW_BOTTOM}M{x} {y + w / 2}H{x + w}"
        body += (f'<path d="{_arch(x, y, w, h)}" fill="none" stroke="{OUTLINE}" stroke-width="10"/><path d="{bars}" stroke="{OUTLINE}" stroke-width="16"/>'
                 f'<path d="{bars}" stroke="{WOOD}" stroke-width="7"/>')
    x, y, w, h = SILL
    return body + (f'<path d="M{x} {y + 5}H{x + w}V{y + 24}L{x + w - 12} {y + h - 5}H{x + 12}L{x} {y + 24}Z" fill="{SAND}" stroke="{OUTLINE}" '
                   'stroke-width="10" stroke-linejoin="round"/>'), defs


def gift():
    """On a field of 200x200."""
    line = f'stroke="{OUTLINE}" stroke-width="8" stroke-linejoin="round"'
    return (f'<path d="M22 92H178V190H22Z" fill="#c8353f" {line}/><path d="M100 92H174V186H100Z" fill="#a52835"/><path d="M12 58H188V96H12Z" fill="#ee5566" {line}/>'
            f'<path d="M82 58H118V190H82Z" fill="#ffc64d" {line}/><path d="M100 58C60 60 40 40 52 22C68 4 96 28 100 58C104 28 132 4 148 22C160 40 140 60 100 58Z" fill="#ffc64d" {line}/>')
