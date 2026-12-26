"""Full-screen backgrounds, 1080x2400. On other screens they are scaled to cover, so nothing important is near the edges."""
import math
import random

from shapes import GOLD, GOLD_LIGHT, OUTLINE, octagon, polygon, rune, svg, vertical

W, H = 1080, 2400
# Hills reach below the picture, because the whole landscape is moved up.
BOTTOM = H + 400


def _mountains(rnd, y, height, count, dark, lit):
    xs = [-60 + i * (W + 120) / count for i in range(count + 1)]
    ridge = [(x, y + (height * (.5 + .5 * rnd.random()) if i % 2 else -height * (.4 + .6 * rnd.random()))) for i, x in enumerate(xs)]
    body = polygon(ridge + [(W + 120, BOTTOM), (-60, BOTTOM)], dark)
    for i in range(2, count, 2):
        (x, top), (nx, ny) = ridge[i], ridge[i + 1 if ridge[i][0] < W / 2 else i - 1]
        # The side turned to the sun.
        body += polygon([(x, top), (nx, ny), ((x * 1.35 + nx * .65) / 2, ny + height * .9)], lit)
    return body


def _hill(y, bump, phase, waves, color):
    points = [(i * W / 40, y + bump * (math.sin(phase + i / 40 * math.tau * waves) + .4 * math.sin(phase * 3 + i / 40 * math.tau * waves * 2.7)))
              for i in range(41)]
    return polygon(points + [(W, BOTTOM), (0, BOTTOM)], color)


def _stone(x, y, w, h, tilt, index, lit_side):
    c, k = w * .24, lit_side
    shape = [(-w * .5, 30), (-w * .47, -h + c), (-w * .47 + c, -h), (w * .4 - c, -h * 1.03), (w * .46, -h + c * 1.2), (w * .5, 30)]
    side = [(k * w / 2, 30), (k * w * .46, -h + c * 1.2), (k * (w * .46 - c), -h), (k * (w / 2 - c * 1.05), -h + c * 1.5), (k * (w / 2 - c * .9), 30)]
    return (f'<g transform="translate({x} {y}) rotate({tilt})">'
            + polygon(shape, "#35204f", 'stroke="#1f1236" stroke-width="10" stroke-linejoin="round"') + polygon(side, "#8a4a6e")
            + f'<circle cx="0" cy="{-h * .55:.1f}" r="{w * .62:.1f}" fill="url(#rune)"/>' + rune(index, 0, -h * .55, w * .21, "#ffc27a", w * .075) + "</g>")


def _cloud(x, y, w, color, opacity):
    return (f'<g fill="{color}" opacity="{opacity}"><rect x="{x}" y="{y}" width="{w}" height="34" rx="17"/>'
            f'<rect x="{x + w * .18:.0f}" y="{y - 26}" width="{w * .5:.0f}" height="40" rx="20"/>'
            f'<rect x="{x + w * .3:.0f}" y="{y + 24}" width="{w * .55:.0f}" height="26" rx="13"/></g>')


def menu_parts():
    """Returns (body, defs). The windows of the shop show the same view."""
    rnd = random.Random(5)
    sky = [(0, "#1b1133"), (.22, "#432563"), (.36, "#8a3f73"), (.45, "#d9694a"), (.53, "#ffb36b")]
    defs = ('<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">' + "".join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in sky)
            + '</linearGradient><radialGradient id="rune"><stop offset="0" stop-color="#ffb36b" stop-opacity=".45"/>'
              '<stop offset="1" stop-color="#ffb36b" stop-opacity="0"/></radialGradient>'
              '<linearGradient id="fade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1b1133" stop-opacity="0"/>'
              '<stop offset="1" stop-color="#1b1133"/></linearGradient>')
    body = f'<rect width="{W}" height="{H}" fill="url(#sky)"/>'
    for _ in range(46):
        x, y = rnd.random() * W, rnd.random() ** 1.4 * 900
        s = rnd.choice([3, 4, 5, 8]) * (1 - y / 1500)
        body += (f'<path d="M{x:.0f} {y - s * 1.6:.1f}L{x + s * .5:.1f} {y:.1f}L{x:.0f} {y + s * 1.6:.1f}L{x - s * .5:.1f} {y:.1f}Z" '
                 f'fill="#ffeed2" opacity="{.9 - y / 1300:.2f}"/>')

    land = "".join(f'<circle cx="540" cy="1330" r="{r}" fill="#ffc98a" opacity="{o}"/>' for r, o in [(560, .12), (440, .16), (330, .25)])
    land += '<circle cx="540" cy="1330" r="235" fill="#ffe2b0"/>'
    land += _cloud(-90, 960, 420, "#9c4a7c", .7) + _cloud(760, 860, 420, "#7d3f7e", .7) + _cloud(690, 1010, 470, "#e98a62", .6) + _cloud(-140, 1080, 430, "#f09a66", .6)
    land += _mountains(rnd, 1400, 150, 10, "#8c3f68", "#b9566a") + _mountains(rnd, 1540, 110, 8, "#64305f", "#864065")
    land += _hill(1640, 34, .4, 1.1, "#4a2756")
    land += _stone(118, 1720, 150, 430, -5, 3, 1) + _stone(300, 1660, 96, 250, 4, 4, 1)
    land += _stone(800, 1660, 100, 270, -4, 0, -1) + _stone(968, 1720, 160, 460, 6, 6, -1)
    land += _hill(1760, 26, 2.6, .9, "#331d4a") + _hill(1930, 30, 4.4, 1.2, "#25163c")
    return body + f'<g transform="translate(0 -350)">{land}</g><rect y="1500" width="{W}" height="900" fill="url(#fade)"/>', defs


def menu():
    return svg(W, H, *menu_parts())


def _rune_pattern():
    body, step, line = "", 180, "#3a2660"
    for row in range(15):
        for column in range(8):
            x, y = column * step + (row % 2) * step / 2, row * step
            body += (f'<path d="M{x} {y - step * .86:.0f}L{x + step * .43:.0f} {y}L{x} {y + step * .86:.0f}L{x - step * .43:.0f} {y}Z" fill="{line}" opacity=".32"/>'
                     + rune(column * 5 + row * 3, x, y, 26, line, 9))
    return body


def runes():
    """The runes of the loadout on one color, for a screen that is read and has many blocks."""
    return svg(W, H, f'<rect width="{W}" height="{H}" fill="#231640"/>' + _rune_pattern())


def bricks():
    """A straight brick wall in the colors of the shop, behind the room of friends. It is quiet, because blocks lie over it."""
    stone, light, dark, joint, edge = "#2f6468", "#3a7476", "#28585c", "#1d4549", "#5a9a96"
    width, height, gap, cut = 216, 100, 8, 10
    rnd = random.Random(5)
    body = f'<rect width="{W}" height="{H}" fill="{joint}"/>'
    for row in range(H // height):
        for column in range(-1, W // width + 1):
            x, y = column * width + row % 2 * width // 2, row * height
            left, right, top, bottom = x + gap / 2, x + width - gap / 2, y + gap / 2, y + height - gap / 2
            fill = rnd.choices((stone, light, dark), (5, 2, 2))[0]
            body += (f'<path d="M{left + cut} {top}H{right - cut}L{right} {top + cut}V{bottom - cut}L{right - cut} {bottom}H{left + cut}L{left} {bottom - cut}V{top + cut}Z" fill="{fill}"/>'
                     f'<path d="M{left + cut} {top + 3}H{right - cut}" stroke="{edge}" stroke-width="4" stroke-opacity=".4" stroke-linecap="round"/>')
    defs = ('<linearGradient id="shade" x1="0" y1="0" x2="0" y2="1">'
            + "".join(f'<stop offset="{o}" stop-color="{OUTLINE}" stop-opacity="{a}"/>' for o, a in ((0, .45), (.35, .12), (.65, .12), (1, .6))) + "</linearGradient>")
    return svg(W, H, body + f'<rect width="{W}" height="{H}" fill="url(#shade)"/>', defs)


def loadout():
    defs = ('<linearGradient id="base" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2a1a48"/><stop offset="1" stop-color="#1b1133"/></linearGradient>'
            '<radialGradient id="light" cx=".5" cy="0" r="1"><stop offset="0" stop-color="#5a3a8c"/><stop offset="1" stop-color="#5a3a8c" stop-opacity="0"/></radialGradient>')
    body = f'<rect width="{W}" height="{H}" fill="url(#base)"/>' + _rune_pattern()
    return svg(W, H, body + f'<rect width="{W}" height="1100" fill="url(#light)" opacity=".75"/>', defs)


def case_runes():
    """The runes and diamonds of the background once more, over the case of the loadout. The picture repeats sideways."""
    body, step, line, width, height = "", 180, "#6a48a8", 1440, 768
    for row in range(-1, 6):
        for column in range(-1, 9):
            x, y = column * step + (row % 2) * step / 2, row * step + 20
            body += (f'<path d="M{x} {y - step * .86:.0f}L{x + step * .43:.0f} {y}L{x} {y + step * .86:.0f}L{x - step * .43:.0f} {y}Z" fill="{line}" opacity=".16"/>'
                     + rune((column % 8) * 5 + row * 3, x, y, 26, line, 9, 'opacity=".45"'))
    return svg(width, height, body)


def match():
    rnd = random.Random(3)
    defs = ('<radialGradient id="base" cx=".5" cy=".37" r=".62"><stop offset="0" stop-color="#7a4a8c"/><stop offset=".55" stop-color="#432a66"/>'
            '<stop offset="1" stop-color="#1d1236"/></radialGradient>')
    body, height = f'<rect width="{W}" height="{H}" fill="url(#base)"/>', 150
    for row in range(H // height):
        x, y = -rnd.random() * 160, row * height
        while x < W:
            w = 190 + rnd.random() * 130
            block = [(16, 5), (w - 16, 5), (w - 5, 16), (w - 5, height - 16), (w - 16, height - 5), (16, height - 5), (5, height - 16), (5, 16)]
            body += polygon([(x + px, y + py) for px, py in block], "#cdb4ff", f'opacity="{.05 + rnd.random() * .09:.2f}"')
            if rnd.random() < .3:
                body += rune(int(x) + row, x + w / 2, y + height / 2, 34, "#d7bcff", 10, 'opacity=".28"')
            x += w
    return svg(W, H, body, defs)


# Light and dark of the sky, then the dark and the lit side of the mountains.
CARD_COLORS = {
    "mythical": ("#bfeeb0", "#3f9a6e", "#256b55", "#3f9a6e"),
    "barbarians": ("#ffd3a0", "#d9644a", "#96344a", "#c4554a"),
    "mages": ("#c6ecff", "#4a86dc", "#2d55a8", "#4a86dc"),
    "court": ("#fff0b8", "#eda63c", "#b56a2c", "#dd9238"),
    "doom": ("#d3dcf2", "#7284b0", "#4a5885", "#7284b0"),
    "pirates": ("#c4f6ec", "#2aa3a8", "#17646f", "#2aa3a8"),
    "commanders": ("#ffe2b0", "#e9784f", "#a8405a", "#d5664f"),
}


PORTRAIT = (246, 216)


def _portrait(inset, cut):
    return octagon(inset, inset, PORTRAIT[0] - 2 * inset, PORTRAIT[1] - 2 * inset, cut)


def commander_portrait():
    """Behind the commander in the loadout: the scenery of its card, but oblong."""
    light, dark, shade, lit = CARD_COLORS["commanders"]
    body = '<g clip-path="url(#window)"><rect width="246" height="216" fill="url(#sky)"/>'
    body += "".join(f'<circle cx="123" cy="104" r="{r}" fill="{light}" fill-opacity="{opacity}"/>' for r, opacity in [(110, .28), (78, .42)])
    for peak, left, right in [((38, 100), -40, 116), ((208, 88), 100, 290)]:
        body += polygon([(left, 216), peak, (right, 216)], shade) + polygon([peak, (right, 216), (peak[0] + 14, 216)], lit)
    return svg(*PORTRAIT, body + "</g>", vertical("sky", dark, light) + f'<clipPath id="window"><path d="{_portrait(10, 26)}"/></clipPath>')


def commander_portrait_front():
    """The gold frame, which goes over the commander."""
    body = (f'<path d="{_portrait(0, 34)}{_portrait(20, 22)}" fill="{OUTLINE}" fill-rule="evenodd"/>'
            f'<path d="{_portrait(6, 31)}{_portrait(15, 25)}" fill="url(#rim)" fill-rule="evenodd"/>')
    return svg(*PORTRAIT, body, vertical("rim", GOLD_LIGHT, GOLD))


def character_card(name):
    """Behind the figure of a character card, in the window of 208x226 at (16, 16). As on the menu, a pale sun stands behind the figure and
    the mountains are only at the sides, so the middle looks far away."""
    light, dark, shade, lit = CARD_COLORS[name]
    body = '<rect x="16" y="16" width="208" height="226" fill="url(#sky)"/>'
    body += "".join(f'<circle cx="120" cy="114" r="{r}" fill="{light}" fill-opacity="{opacity}"/>' for r, opacity in [(94, .28), (66, .42)])
    for ridge in [[(-34, 242), (16, 118), (78, 242)], [(160, 242), (224, 108), (290, 242)]]:
        body += polygon(ridge, dark, 'fill-opacity=".55"')
    # In front: the peak, both feet, and the edge between the dark and the lit side.
    for peak, left, right, edge in [((40, 142), -28, 92, [(56, 200), (62, 242)]), ((194, 137), 112, 262, [(208, 196), (226, 242)])]:
        body += polygon([(left, 242), peak, (right, 242)], shade) + polygon([peak, (right, 242), *reversed(edge)], lit)
    defs = f'<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{dark}"/><stop offset=".85" stop-color="{light}"/></linearGradient>'
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="624" height="678" viewBox="16 16 208 226">'
            f'<defs>{defs}</defs>{body}</svg>\n')
