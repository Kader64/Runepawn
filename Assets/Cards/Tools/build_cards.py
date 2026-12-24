"""Draws the character of every card from its 3D model. Usage: build_cards.py [character ...], all without a name.

Needs Node, once `npm install` in `figures/`, and Pillow, NumPy and SciPy. The camera of each character is in
`figures.json`: the height it looks at, how much of the height it sees, and the turn of the character.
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
OUTLINE = (27, 17, 51)

# The window of the card in card units, and how many pixels of the picture one unit takes.
WINDOW_X, WINDOW_Y, WINDOW_WIDTH, WINDOW_HEIGHT = 16, 16, 208, 226
SCALE = 3
# The part of the window a figure may use, with 8 left on each side, and the cut of the corners.
TOP, LEFT, RIGHT, CUT = 28, 28, 212, 20
WIDEST = 250  # Keeps small heads from being blown up.


def ink(folder, name):
    """The colors of a figure with dark lines around it, between its parts and on its sharp edges."""
    color = np.asarray(Image.open(folder / f"{name}-color.png").convert("RGBA"))
    normal = np.asarray(Image.open(folder / f"{name}-normal.png").convert("RGB")).astype(np.int16)
    depth = np.asarray(Image.open(folder / f"{name}-depth.png").convert("RGBA")).astype(np.float32)
    figure = color[..., 3] > 128
    distance = (depth[..., 0] / 255 + depth[..., 1] / 255 / 255) * 8 + 4
    distance[~figure] = 12

    step = ndimage.grey_dilation(distance, size=(3, 3)) - distance
    bend = (ndimage.maximum_filter(normal, size=(3, 3, 1)) - ndimage.minimum_filter(normal, size=(3, 3, 1))).max(2)
    part = depth[..., 2]
    other_part = ndimage.maximum_filter(part, 3) - ndimage.minimum_filter(part, 3) > 2
    thick = (step > 0.09) & figure
    thin = ((step > 0.03) | (bend > 95) | other_part) & figure
    labels, count = ndimage.label(thin, np.ones((3, 3)))
    thin = (ndimage.sum_labels(thin, labels, np.arange(count + 1)) > 70)[labels]  # Without specks.

    disk = lambda radius: np.hypot(*np.mgrid[-radius:radius + 1, -radius:radius + 1]) <= radius + 0.3
    lines = ndimage.binary_dilation(thin, disk(3)) | ndimage.binary_dilation(thick, disk(6))
    drawing = np.zeros_like(color)
    drawing[..., :3] = OUTLINE
    drawing[..., 3] = np.where(ndimage.distance_transform_edt(~figure) < 15, 255, 0)
    fill = figure & ~lines
    drawing[fill, :3] = color[fill, :3]
    return Image.fromarray(drawing).resize((1200, 1400), Image.LANCZOS)


def place(name, drawing):
    """The position and the width of a drawing on the card: the largest at which only the body touches the window."""
    shape = np.asarray(drawing)[..., 3] > 40
    if shape[:1300, 0].any() or shape[:1300, -1].any() or shape[0].any():
        sys.exit(f"{name} is cut by the camera, change figures.json")
    top = np.argmax(shape.any(1))
    for width in np.arange(WIDEST, 120, -1.0):
        unit = width / 1200
        y = TOP - top * unit
        rows = np.arange(top, 1400)
        heights = y + rows * unit
        rows, heights = rows[heights < 205], heights[heights < 205]
        starts = np.array([np.argmax(shape[row]) for row in rows]) * unit
        ends = np.array([1200 - np.argmax(shape[row][::-1]) for row in rows]) * unit
        corner = np.maximum(0, TOP + CUT - heights)
        lowest, highest = (LEFT + corner - starts).max(), (RIGHT - corner - ends).min()
        if lowest <= highest and y + 1400 * unit >= WINDOW_Y + WINDOW_HEIGHT:
            body = shape[rows[-1] - 20]
            middle = (np.argmax(body) + 1200 - np.argmax(body[::-1])) / 2 * unit
            return float(np.clip(120 - middle, lowest, highest)), float(y), float(width)
    sys.exit(f"{name} does not fit in the window")


def card_picture(name, drawing):
    x, y, width = place(name, drawing)
    picture = Image.new("RGBA", (WINDOW_WIDTH * SCALE, WINDOW_HEIGHT * SCALE), (0, 0, 0, 0))
    drawing = drawing.resize((round(width * SCALE), round(width * SCALE * 1400 / 1200)), Image.LANCZOS)
    picture.paste(drawing, (round((x - WINDOW_X) * SCALE), round((y - WINDOW_Y) * SCALE)))
    return picture


names = sys.argv[1:] or list(json.loads((HERE / "figures.json").read_text()))
with tempfile.TemporaryDirectory() as folder:
    subprocess.run(["node", HERE / "figures/render.js", folder, *names], check=True)
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name in names:
        card_picture(name, ink(Path(folder), name)).save(OUTPUT / f"{name}.png")
