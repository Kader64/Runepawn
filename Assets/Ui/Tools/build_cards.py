"""Draws the figures of the character cards from the 3D models: flat tones with ink lines, placed in the window of the card.

    python3 Assets/Ui/Tools/build_cards.py shaman runemage

Without names it draws all of them. Needs Node, once `npm install` in `pictures/`, Pillow, NumPy and SciPy.
A new character needs a line in VIEWS. The frames of the cards come from `build_ui.py`.
"""
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = Path(__file__).parent
OUTPUT = HERE.parents[2] / "Client/Assets/Cards"
INK = (27, 17, 51)  # OUTLINE in shapes.py

DRAWING = (1200, 1400)
# In units of the card, 240 x 322. The figure keeps 8 from the frame of the window, also from its cut corners.
WINDOW = (16, 16, 208, 226)
TOP, LEFT, RIGHT, CUT = 28, 28, 212, 20
WIDEST = 250  # so that small heads are not blown up
PIXELS = 3  # of the picture for one unit


def pawn(turn, middle=1.02, height=1.55):
    return {"middle": middle, "height": height, "turn": turn, "commander": False}


def commander(turn, middle, height):
    return pawn(turn, middle, height) | {"commander": True}


# The middle and the height of what the camera sees have to hold the whole head. The body goes out at the bottom.
VIEWS = {
    "wolf": pawn(-.35, .954), "wizard": pawn(.3, 1.005), "phoenix": pawn(-.25, 1.009), "snowman": pawn(.3), "siren": pawn(-.25, 1.007),
    "inferno": pawn(.25), "trapper": pawn(-.3), "berserker": pawn(.3, .968), "alchemist": pawn(-.25), "poisoner": pawn(.3, .971),
    "jester": pawn(-.25, .8, 1.75), "assassin": pawn(.35, 1), "chivalry": pawn(-.4), "famine": pawn(.25), "soul_collector": pawn(-.25, .92, 1.42),
    "shaman": pawn(-.3, .98, 1.6), "chronomancer": pawn(.3, .90, 1.4), "runemage": pawn(-.25, .92, 1.42),
    "cannoneer": pawn(.35, 1.0, 1.6), "boatswain": pawn(-.3, 1.05, 1.7), "captain": pawn(-.25, 1.05, 1.7),
    "oracle": commander(-.2, 1.3, 1.95), "herald": commander(.2, 1.304, 2.15),
}


def disk(radius):
    y, x = np.mgrid[-radius:radius + 1, -radius:radius + 1]
    return np.hypot(y, x) <= radius + .3


def ink(folder, name):
    """Puts lines where the depth, the direction of the surface or the part of the model changes."""
    def read(kind, mode):
        return np.asarray(Image.open(folder / f"{name}-{kind}.png").convert(mode))

    color, normal, packed = read("color", "RGBA"), read("normal", "RGB").astype(np.int16), read("depth", "RGBA").astype(np.float32)
    solid = color[..., 3] > 128
    depth = (packed[..., 0] / 255 + packed[..., 1] / 255 / 255) * 8 + 4
    depth[~solid] = 12
    # This pixel is in front of a neighbour.
    step = ndimage.grey_dilation(depth, size=(3, 3)) - depth
    bend = (ndimage.maximum_filter(normal, size=(3, 3, 1)) - ndimage.minimum_filter(normal, size=(3, 3, 1))).max(2)
    part = packed[..., 2]
    border = ndimage.maximum_filter(part, 3) - ndimage.minimum_filter(part, 3) > 2

    thick = (step > .09) & solid
    thin = ((step > .03) | (bend > 95) | border) & solid
    # Without specks.
    labels, count = ndimage.label(thin, np.ones((3, 3)))
    thin = (ndimage.sum_labels(thin, labels, np.arange(count + 1)) > 70)[labels]
    line = ndimage.binary_dilation(thin, disk(3)) | ndimage.binary_dilation(thick, disk(6))

    result = np.zeros_like(color)
    result[..., :3] = INK
    result[..., 3] = np.where(ndimage.distance_transform_edt(~solid) < 15, 255, 0)
    fill = solid & ~line
    result[fill, :3] = color[fill, :3]
    return Image.fromarray(result).resize(DRAWING, Image.LANCZOS)


def place(name, figure):
    """Returns left, top and width on the card: the largest size at which nothing but the body at the bottom touches the frame."""
    shape = np.asarray(figure)[..., 3] > 40
    columns, rows = DRAWING
    if shape[:1300, 0].any() or shape[:1300, -1].any() or shape[0].any():
        raise SystemExit(f"{name} is cut on the drawing. Change its line in VIEWS.")
    first = np.argmax(shape.any(1))
    for width in np.arange(WIDEST, 120, -1.):
        scale = width / columns
        top = TOP - first * scale
        lines = np.arange(first, rows)
        heights = top + lines * scale
        lines, heights = lines[heights < 205], heights[heights < 205]
        lefts = np.array([np.argmax(shape[y]) for y in lines]) * scale
        rights = np.array([columns - np.argmax(shape[y][::-1]) for y in lines]) * scale
        corner = np.maximum(0, TOP + CUT - heights)
        lowest, highest = (LEFT + corner - lefts).max(), (RIGHT - corner - rights).min()
        if lowest <= highest and top + rows * scale >= WINDOW[1] + WINDOW[3]:
            # The body stands in the middle, moved only as far as the figure needs.
            body = shape[lines[-1] - 20]
            middle = (np.argmax(body) + columns - np.argmax(body[::-1])) / 2 * scale
            return float(np.clip(120 - middle, lowest, highest)), float(top), float(width)
    raise SystemExit(f"{name} does not fit on the card. Change its line in VIEWS.")


def layer(name, figure):
    left, top, width = place(name, figure)
    x, y, w, h = WINDOW
    size = (round(width * PIXELS), round(width * PIXELS * DRAWING[1] / DRAWING[0]))
    result = Image.new("RGBA", (w * PIXELS, h * PIXELS), (0, 0, 0, 0))
    result.paste(figure.resize(size, Image.LANCZOS), (round((left - x) * PIXELS), round((top - y) * PIXELS)))
    return result


if __name__ == "__main__":
    names = sys.argv[1:] or list(VIEWS)
    with tempfile.TemporaryDirectory() as temporary:
        folder = Path(temporary)
        (folder / "views.json").write_text(json.dumps({name: VIEWS[name] for name in names}))
        subprocess.run(["node", HERE / "pictures/render.js", folder, folder / "views.json"], check=True)
        for name in names:
            layer(name, ink(folder, name)).save(OUTPUT / f"{name}.png")
            print(name)
