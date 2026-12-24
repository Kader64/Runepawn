"""Draws the textures of the effects. They are mostly white, because each effect tints them.

python3 Assets/Effects/Tools/build_textures.py
"""
import math

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from paths import TEXTURES, save_texture

DETAIL = 4  # shapes are drawn this many times larger and then reduced


def polygon_star(center, points, outer, inner, turn=0.0):
    result = []
    for i in range(points * 2):
        angle = turn + math.pi * i / points
        r = inner if i % 2 else outer
        result.append((center + r * math.sin(angle), center - r * math.cos(angle)))
    return result


def field(size):
    """Distance from the centre and angle for every pixel, with the edge of the picture at 1."""
    axis = (np.arange(size) + .5) / size * 2 - 1
    x, y = np.meshgrid(axis, axis)
    return np.hypot(x, y), np.arctan2(x, -y), x, y


def from_alpha(alpha, shade=None):
    alpha = np.clip(alpha, 0, 1)
    white = np.ones_like(alpha) if shade is None else np.clip(shade, 0, 1)
    return Image.fromarray((np.dstack([white, white, white, alpha]) * 255).astype("uint8"), "RGBA")


def drawn(size, draw_shape, grow=0):
    """A solid shape with a darker rim, so it stays readable on bright tiles."""
    big = size * DETAIL
    inside = Image.new("L", (big, big))
    draw_shape(ImageDraw.Draw(inside), big / 2, big / 2)
    rim = inside.filter(ImageFilter.MaxFilter(2 * (big // 40) + 1))
    shade = Image.composite(Image.new("L", (big, big), 255), Image.new("L", (big, big), 120), inside)
    image = Image.merge("RGBA", (shade, shade, shade, rim))
    return image.resize((size, size), Image.LANCZOS)


def glow():
    r, *_ = field(128)
    return from_alpha(np.clip(1 - r, 0, 1) ** 2)


def ring():
    r, *_ = field(256)
    line = np.exp(-((r - .86) / .045) ** 2)
    inner = np.where(r < .86, np.clip((r - .45) / .41, 0, 1) ** 2 * .45, 0)
    return from_alpha(np.maximum(line, inner))


def sparkle():
    r, _, x, y = field(128)
    cross = np.clip(1 - r, 0, 1) * (.018 / (np.abs(x) * np.abs(y) + .018))
    return from_alpha(np.clip(cross * 1.6, 0, 1))


def star():
    return drawn(128, lambda d, c, r: d.polygon(polygon_star(c, 5, r * .88, r * .42), fill=255))


def impact():
    size = 256
    r, angle, *_ = field(size)
    rays = np.zeros_like(r)
    random = np.random.default_rng(3)
    for i in range(13):
        middle = -math.pi + (i + .5) * 2 * math.pi / 13 + random.uniform(-.08, .08)
        reach = random.uniform(.72, .98)
        away = np.abs((angle - middle + math.pi) % (2 * math.pi) - math.pi)
        rays = np.maximum(rays, (reach - r) - away * r * 2.6)
    body = np.maximum(rays, .42 - r)
    return from_alpha(body / .02, .55 + np.clip(body / .16, 0, 1) * .45)


def beam():
    axis = (np.arange(128) + .5) / 128
    x, y = np.meshgrid(axis * 2 - 1, axis)
    side = np.clip(1 - np.abs(x), 0, 1)
    end = .87 + .10 * np.sqrt(1 - x ** 2)  # a rounded bottom, so the beam seems to stand in a circle
    bottom = np.clip((end - y) / .10, 0, 1)
    return from_alpha(np.clip(side * 2.2, 0, 1) ** 1.5 * np.clip(y * 1.25, 0, 1) ** 1.3 * bottom)


def magic_circle():
    """Rings and invented signs. They must not look like historical runes."""
    size = 512 * 2
    image = Image.new("L", (size, size))
    draw = ImageDraw.Draw(image)
    c = size / 2

    def circle(r, width):
        draw.ellipse((c - r * c, c - r * c, c + r * c, c + r * c), outline=255, width=int(width * c))

    circle(.96, .035)
    circle(.70, .022)
    circle(.30, .02)
    for turn in (0, math.pi / 4):
        corners = [(c + .69 * c * math.sin(turn + i * math.pi / 2), c - .69 * c * math.cos(turn + i * math.pi / 2)) for i in range(5)]
        draw.line(corners, fill=255, width=int(.02 * c), joint="curve")
    signs = ([(-1, 1), (0, -1), (1, 1)], [(-1, 0), (0, -1), (1, 0), (0, 1), (-1, 0)], [(-1, -1), (0, 1), (1, -1), (0, 0), (-1, -1)])
    for i in range(12):
        angle, sign = i * math.pi / 6, signs[i % 3]
        x, y = .83 * math.sin(angle), -.83 * math.cos(angle)
        points = [(c + c * (x + .055 * (px * math.cos(angle) - py * math.sin(angle))),
                   c + c * (y + .055 * (px * math.sin(angle) + py * math.cos(angle)))) for px, py in sign]
        draw.line(points, fill=255, width=int(.024 * c), joint="curve")
    alpha = np.asarray(image.resize((512, 512), Image.LANCZOS)) / 255
    soft = np.asarray(image.filter(ImageFilter.GaussianBlur(14)).resize((512, 512))) / 255
    return from_alpha(np.maximum(alpha, soft * .55))


def bubble():
    r, _, x, y = field(128)
    rim = np.clip((r - .45) / .43, 0, 1) ** 2.2
    shine = np.exp(-(((x + .36) / .17) ** 2 + ((y + .40) / .12) ** 2))
    return from_alpha(np.where(r < .92, np.maximum(np.maximum(rim, shine), .25), np.clip((.96 - r) / .04, 0, 1)))


def jester_shield():
    """A see-through ball with the diamond pattern of the Jester's clothes, in its own colours."""
    size = 512
    r, _, x, y = field(size)
    ball = np.sqrt(np.clip(1 - (r / .93) ** 2, 0, 1))
    u, v = x / (ball + .55) * 3.1, y / (ball + .55) * 2.1
    pattern = (np.floor(u + v) + np.floor(u - v)) % 2 == 0
    edge = np.minimum(np.abs((u + v + .5) % 1 - .5), np.abs((u - v + .5) % 1 - .5))
    color = np.where(pattern[..., None], np.array([1, .25, .60]), np.array([.10, .82, .70]))
    lines = np.clip(1 - edge / .045, 0, 1)[..., None]
    color = color * (1 - lines) + np.array([1, .88, .45]) * lines
    rim = np.clip((r - .70) / .20, 0, 1) ** 2
    color = color * (1 - rim[..., None]) + np.array([1, .93, .62]) * rim[..., None]
    shine = np.exp(-(((x + .34) / .22) ** 2 + ((y + .46) / .13) ** 2))
    color = np.clip(color + shine[..., None], 0, 1)
    alpha = np.clip(.42 + rim * .58 + lines[..., 0] * .4 + shine * .5, 0, 1) * np.clip((.93 - r) / .015, 0, 1)
    return Image.fromarray((np.dstack([color, alpha]) * 255).astype("uint8"), "RGBA").resize((256, 256), Image.LANCZOS)


def paw():
    def shape(draw, c, r):
        def oval(x, y, w, h):
            draw.ellipse((c + (x - w) * r, c + (y - h) * r, c + (x + w) * r, c + (y + h) * r), fill=255)

        oval(0, .38, .42, .32)
        oval(-.26, .48, .24, .24)
        oval(.26, .48, .24, .24)
        for x, y in ((-.62, -.06), (-.24, -.42), (.24, -.42), (.62, -.06)):
            oval(x, y, .17, .24)

    return drawn(128, shape)


def eye():
    """The Oracle's eye, in its own colours."""
    size = 256
    r, _, x, y = field(size)
    inside = np.minimum(1.02 - np.hypot(x, y - .52), 1.02 - np.hypot(x, y + .52))  # where two circles overlap
    color = np.ones((size, size, 3)) * np.array([1, .98, .90])
    for limit, tint in ((.36, (.05, .42, .50)), (.31, (.20, .92, .82)), (.15, (.09, .06, .20))):
        color = np.where(r[..., None] < limit, np.array(tint), color)
    shine = np.hypot(x + .11, y + .12) < .07
    color = np.where(shine[..., None], 1.0, color)
    color = np.where(inside[..., None] < .10, np.array([1, .78, .25]), color)
    color = np.where(inside[..., None] < .025, np.array([.42, .20, .10]), color)
    alpha = np.clip(inside / .012, 0, 1)
    return Image.fromarray((np.dstack([color, alpha]) * 255).astype("uint8"), "RGBA")


def slash():
    r, angle, x, y = field(256)
    outer = np.hypot(x, y - .15) - .80
    inner = np.hypot(x, y - .42) - .86
    body = np.minimum(-outer, inner)
    return from_alpha(body / .02, .5 + np.clip(body / .07, 0, 1) * .5)


def flame():
    """A tongue of fire in three colours, like on the icon of the ability. Each point: x, y and the two handles before it."""
    size = 128 * DETAIL
    outside = [(52, 12, 10, -56, 50, -36), (0, 70, 53, 48, 28, 70), (-52, 12, -28, 70, -53, 48), (-32, -40, -51, -8, -40, -22),
               (-16, -20, -28, -28, -24, -22), (4, -84, -18, -44, -10, -66)]
    middle = [(34, 24, 8, -18, 34, -6), (0, 62, 34, 48, 18, 62), (-34, 24, -18, 62, -34, 48), (-20, -8, -34, 10, -26, 2),
              (-6, 4, -16, 0, -12, 4), (2, -38, -8, -12, -4, -26)]
    heart = [(17, 40, 4, 20, 17, 26), (0, 60, 17, 53, 9, 60), (-17, 40, -9, 60, -17, 53), (0, 8, -17, 26, -4, 20)]

    def outline(curves):
        points, (x, y) = [], curves[-1][:2]
        for end_x, end_y, ax, ay, bx, by in curves:
            for step in range(1, 17):
                t = step / 16
                a, b, c, d = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
                points.append((size / 2 + (a * x + b * ax + c * bx + d * end_x) * size / 180,
                               size / 2 + (a * y + b * ay + c * by + d * end_y + 7) * size / 180))
            x, y = end_x, end_y
        return points

    inside = Image.new("L", (size, size))
    ImageDraw.Draw(inside).polygon(outline(outside), fill=255)
    image = Image.new("RGB", (size, size), "#a02318")
    draw = ImageDraw.Draw(image)
    for curves, code in ((outside, "#ff7424"), (middle, "#ffb62e"), (heart, "#fff3b0")):
        draw.polygon(outline(curves), fill=code)
    image.putalpha(inside.filter(ImageFilter.MaxFilter(2 * (size // 55) + 1)))
    return image.resize((128, 128), Image.LANCZOS)


def ear():
    """An ear of wheat."""
    def shape(draw, c, r):
        def grain(x, y, turn):
            points = []
            for i in range(24):
                a = 2 * math.pi * i / 24
                px, py = .13 * math.sin(a) * (1 - .35 * abs(math.cos(a))), -.17 * math.cos(a)
                points.append((c + (x + px * math.cos(turn) - py * math.sin(turn)) * r, c + (y + px * math.sin(turn) + py * math.cos(turn)) * r))
            draw.polygon(points, fill=255)

        draw.line((c, c + .9 * r, c, c - .3 * r), fill=255, width=int(.07 * r))
        grain(0, -.74, 0)
        for i in range(4):
            for side in (-1, 1):
                grain(side * .22, -.46 + i * .31, side * .5)

    return drawn(128, shape)


def note():
    def shape(draw, c, r):
        def at(x, y):
            return c + x * r, c + y * r

        for x, y in ((-.38, .58), (.42, .42)):
            draw.ellipse((*at(x - .26, y - .20), *at(x + .26, y + .20)), fill=255)
        draw.polygon([at(-.24, .58), at(-.24, -.62), at(.68, -.80), at(.68, .42), at(.52, .42), at(.52, -.42), at(-.10, -.30), at(-.10, .58)], fill=255)

    return drawn(128, shape)


def horseshoe():
    def shape(draw, c, r):
        outside, inside = [], []
        for i in range(61):
            a = math.radians(-148 + 296 * i / 60)
            outside.append((c + .80 * r * math.sin(a), c - .86 * r * math.cos(a)))
            inside.append((c + .44 * r * math.sin(a), c - .50 * r * math.cos(a)))
        draw.polygon(outside + inside[::-1], fill=255)
        for i in range(6):
            a = math.radians(-110 + 44 * i)
            x, y = c + .62 * r * math.sin(a), c - .68 * r * math.cos(a)
            draw.ellipse((x - .075 * r, y - .075 * r, x + .075 * r, y + .075 * r), fill=0)

    return drawn(128, shape)


def snowflake():
    def shape(draw, c, r):
        for i in range(6):
            a = math.pi * i / 3

            def at(along, aside=0.0):
                return c + r * (along * math.sin(a) + aside * math.cos(a)), c - r * (along * math.cos(a) - aside * math.sin(a))

            draw.line((*at(0), *at(.86)), fill=255, width=int(.13 * r))
            for start, reach in ((.34, .24), (.60, .18)):
                for side in (-1, 1):
                    draw.line((*at(start), *at(start + reach, side * reach)), fill=255, width=int(.11 * r))

    return drawn(128, shape)


def flask():
    """An empty bottle with a light band where the potion is, so the tint shows through."""
    def shape(draw, c, r):
        draw.ellipse((c - .62 * r, c - .30 * r, c + .62 * r, c + .90 * r), fill=255)
        draw.rectangle((c - .20 * r, c - .70 * r, c + .20 * r, c), fill=255)
        draw.rounded_rectangle((c - .32 * r, c - .90 * r, c + .32 * r, c - .68 * r), .08 * r, fill=255)

    return drawn(128, shape)


def shield():
    """A see-through ball with a bright rim and a light pattern of hexagons."""
    r, _, x, y = field(256)
    ball = np.sqrt(np.clip(1 - (r / .93) ** 2, 0, 1))
    u, v = x / (ball + .9) * 4.4, y / (ball + .9) * 4.4
    # Distance to the border of the nearest hexagon.
    near = np.full(r.shape, 9.0)
    second = np.full(r.shape, 9.0)
    for row in range(-5, 6):
        for column in range(-5, 6):
            away = np.hypot(u - (column + .5 * (row % 2)), v - row * .866)
            second = np.where(away < near, near, np.minimum(second, away))
            near = np.minimum(near, away)
    lines = np.clip(1 - (second - near) / .10, 0, 1)
    rim = np.clip((r - .62) / .30, 0, 1) ** 2.4
    shine = np.exp(-(((x + .34) / .20) ** 2 + ((y + .48) / .11) ** 2))
    return from_alpha(np.clip(.12 + rim * .85 + lines * .20 + shine * .8, 0, 1) * np.clip((.93 - r) / .02, 0, 1))


def band():
    """A solid ring with a darker rim, for effects which stay on a pawn."""
    r, *_ = field(256)
    body = np.minimum(.97 - r, r - .74)
    return from_alpha(body / .02, .58 + np.clip((body - .02) / .03, 0, 1) * .42)


def rage():
    """A jagged ring, seen from above."""
    r, angle, *_ = field(256)
    teeth = np.abs((angle / (2 * math.pi) * 14) % 1 - .32) / .68
    edge = .97 - .27 * np.clip(teeth, 0, 1)
    body = np.minimum(edge - r, r - .56)
    return from_alpha(body / .02, .62 + np.clip(body / .09, 0, 1) * .38)


def firebird():
    """The Phoenix with spread wings, in its own colours."""
    size = 256 * DETAIL
    c = size / 2
    outside = Image.new("L", (size, size))
    image = Image.new("RGB", (size, size), "#8e1030")

    def feather(root, tip, width, code):
        (x0, y0), (x1, y1) = root, tip
        dx, dy = x1 - x0, y1 - y0
        long = math.hypot(dx, dy)
        nx, ny = -dy / long * width, dx / long * width
        points = [(x0, y0), (x0 + dx * .35 + nx * .8, y0 + dy * .35 + ny * .8), (x0 + dx * .65 + nx, y0 + dy * .65 + ny), (x1, y1),
                  (x0 + dx * .65 - nx, y0 + dy * .65 - ny), (x0 + dx * .35 - nx * .8, y0 + dy * .35 - ny * .8)]
        points = [(c + px * c, c + py * c) for px, py in points]
        ImageDraw.Draw(outside).polygon(points, fill=255)
        ImageDraw.Draw(image).polygon(points, fill=code)

    for side in (-1, 1):
        for tip, width, code in (((.20, .90), .06, "#e8362c"), ((.38, .78), .05, "#ff8420")):
            feather((0, .20), (side * tip[0], tip[1]), width, code)
        for i, code in enumerate(("#d02a34", "#e8362c", "#f4552a", "#ff7424", "#ff8f22", "#ffab2c", "#ffc43a")):
            a = math.radians(112 - i * 15)
            root = (side * (.10 + .045 * i), .10 - .05 * i)
            feather(root, (side * (.20 + .74 * math.sin(a)), .02 - .84 * math.cos(a) * (1 if i > 1 else .7)), .075, code)
    feather((0, .15), (0, .95), .07, "#ffc43a")
    for x, code in ((-.12, "#ff8420"), (.12, "#ff8420"), (0, "#ffe08a")):
        feather((0, -.36), (x, -.86), .035, code)
    draw = ImageDraw.Draw(image)
    for d, code in ((ImageDraw.Draw(outside), 255), (draw, "#e8362c")):
        d.ellipse((c - .15 * c, c - .28 * c, c + .15 * c, c + .36 * c), fill=code)
        d.ellipse((c - .13 * c, c - .52 * c, c + .13 * c, c - .22 * c), fill=code)
    draw.ellipse((c - .08 * c, c - .14 * c, c + .08 * c, c + .24 * c), fill="#ffc43a")
    draw.polygon([(c - .06 * c, c - .37 * c), (c + .06 * c, c - .37 * c), (c, c - .22 * c)], fill="#ffd75e")
    for side in (-1, 1):
        draw.ellipse((c + side * .06 * c - .02 * c, c - .43 * c, c + side * .06 * c + .02 * c, c - .39 * c), fill="#2a0a1c")
    image.putalpha(outside.filter(ImageFilter.MaxFilter(2 * (size // 90) + 1)))
    return image.resize((256, 256), Image.LANCZOS)


for texture in (glow, ring, sparkle, star, impact, beam, magic_circle, bubble, jester_shield, paw, eye, slash,
                flame, ear, note, horseshoe, snowflake, flask, shield, band, rage, firebird):
    save_texture(texture(), TEXTURES / f"{texture.__name__}.png")
