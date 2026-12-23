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


for texture in (glow, ring, sparkle, star, impact, beam, magic_circle, bubble, jester_shield, paw, eye, slash):
    save_texture(texture(), TEXTURES / f"{texture.__name__}.png")
