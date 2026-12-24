"""Building blocks of the interface graphics. Everything is made of one shape: a carved slab with cut corners."""

OUTLINE = "#1b1133"
GOLD, GOLD_DARK, GOLD_LIGHT = "#d8942b", "#8a4f14", "#ffe19a"
CYAN = "#5ff3ea"

# Top of the face, bottom of the face, edge below it.
PALETTES = {
    "ember": ("#f0744a", "#cf4524", "#7d2413"),
    "violet": ("#7a59b3", "#553a84", "#2c1d47"),
    "gold": ("#ffc766", "#f0a83f", "#9a5a12"),
    "off": ("#5b4d7a", "#483c66", "#2a2040"),
    "night": ("#3d2a66", "#2a1b47", "#150c28"),
    "cream": ("#fff6e3", "#ecd9b4", "#a08455"),
    "blue": ("#5b9bff", "#2a66cf", "#143a80"),
    "red": ("#e8525f", "#b32536", "#621420"),
    "green": ("#4fb878", "#23794a", "#0f4227"),
    "slate": ("#8297c2", "#4b5d8a", "#262f4c"),
    "yellow": ("#ffcf5c", "#d08a1e", "#7a4a0c"),
}

# Rune lines, coordinates from -1 to 1. The same shapes as in Client/Modules/Menu/Controls/Runes.cs.
RUNES = [
    [[(-.4, 1), (-.4, -1)], [(-.4, -.1), (.5, -.9)], [(-.4, .5), (.5, -.3)]],
    [[(.45, -.9), (-.45, 0), (.45, .9)]],
    [[(-.5, 1), (-.5, -1), (.45, -.5), (-.5, 0), (.5, 1)]],
    [[(-.6, 1), (-.6, -1), (.6, 1), (.6, -1), (-.6, 1)]],
    [[(0, -.9), (.6, 0), (0, .9), (-.6, 0), (0, -.9)]],
    [[(-.5, 1), (-.5, -1), (.5, -.3), (.5, 1)]],
    [[(-.6, 1), (-.6, -1), (.6, 0)], [(.6, 1), (.6, -1), (-.6, 0)]],
    [[(-.5, 1), (-.5, -1)], [(.5, 1), (.5, -1)], [(-.5, -.35), (.5, .35)]],
]


def svg(width, height, body, defs=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">'
            f"<defs>{defs}</defs>{body}</svg>\n")


def polygon(points, fill, extra=""):
    return '<polygon points="' + " ".join(f"{x:.1f},{y:.1f}" for x, y in points) + f'" fill="{fill}" {extra}/>'


def rune(index, x, y, size, color, width, extra="", rotation=0):
    lines = " ".join("M" + " L".join(f"{px * size:.1f} {py * size:.1f}" for px, py in line) for line in RUNES[index % len(RUNES)])
    return (f'<path d="{lines}" transform="translate({x:.1f} {y:.1f}) rotate({rotation:.1f})" fill="none" stroke="{color}" '
            f'stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round" {extra}/>')


def gem(x, y, size, color=CYAN):
    return (f'<path d="M{x} {y - size}L{x + size * 1.25} {y}L{x} {y + size}L{x - size * 1.25} {y}Z" fill="{color}" '
            f'stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>')


def octagon(x, y, w, h, cut):
    return (f"M{x + cut} {y}H{x + w - cut}L{x + w} {y + cut}V{y + h - cut}L{x + w - cut} {y + h}"
            f"H{x + cut}L{x} {y + h - cut}V{y + cut}Z")


def vertical(id, top, bottom):
    return f'<linearGradient id="{id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/></linearGradient>'


def glow(id, center, edge, cy=.55, r=.7):
    return f'<radialGradient id="{id}" cx=".5" cy="{cy}" r="{r}"><stop offset="0" stop-color="{center}"/><stop offset="1" stop-color="{edge}"/></radialGradient>'


def slab(w, h, palette, cut, depth, rim=0, sheen=True, stud=False, outline=6):
    """Returns (body, defs). Depth is the visible edge under the face, rim is the width of the gold frame."""
    top, bottom, edge = PALETTES[palette]
    o, r = outline, rim
    W, H = w - o * 2, h - depth - o * 2
    defs = vertical("face", top, bottom) + vertical("rim", GOLD_LIGHT, GOLD)
    body = (f'<path d="{octagon(o, o, W, H + depth, cut)}" fill="{OUTLINE}" stroke="{OUTLINE}" stroke-width="{o * 2}" stroke-linejoin="round"/>'
            f'<path d="{octagon(o, o + depth, W, H, cut)}" fill="{GOLD_DARK if r else edge}"/>')
    if r:
        body += f'<path d="{octagon(o, o, W, H, cut)}" fill="url(#rim)"/>'
    border = f'stroke="{edge}" stroke-width="4"' if r else ""
    body += f'<path d="{octagon(o + r, o + r, W - 2 * r, H - 2 * r, cut - r * .4)}" fill="url(#face)" {border}/>'
    if sheen:
        # Light from above, which fades out before the middle, so that the face has no visible seam.
        defs += ('<linearGradient id="sheen" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".26"/>'
                 '<stop offset=".35" stop-color="#fff" stop-opacity=".1"/><stop offset=".75" stop-color="#fff" stop-opacity="0"/></linearGradient>')
        body += f'<path d="{octagon(o + r, o + r, W - 2 * r, H - 2 * r, cut - r * .4)}" fill="url(#sheen)"/>'
    left, right, high = o + r, o + W - r, o + r
    body += (f'<path d="M{left + 5} {high + cut + 4}L{left + cut + 2} {high + 5}H{right - cut - 2}L{right - 5} {high + cut + 4}" fill="none" '
             'stroke="#fff" stroke-width="5" stroke-linecap="round" stroke-linejoin="round" stroke-opacity=".35"/>')
    if stud:
        middle = o + H / 2
        for x in (o + r / 2 + 1, o + W - r / 2 - 1):
            body += (f'<path d="M{x} {middle - 24}L{x + 17} {middle}L{x} {middle + 24}L{x - 17} {middle}Z" fill="{CYAN}" '
                     f'stroke="{OUTLINE}" stroke-width="6" stroke-linejoin="round"/>')
    return body, defs
