"""Renders the pictures of the interface made from 3D models: the podium, the die and the hollow for a pawn.

Needs Node, once `npm install` in `pictures/`, and Pillow. Run after a change of the pawn base or the die.
"""
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

HERE = Path(__file__).parent
OUTPUT = HERE.parents[2] / "Client/Assets/Ui"


def shifted(mask, y):
    return ImageChops.offset(mask, 0, y)


def dent(outline):
    """Hollow a bit larger than the pawn, with a shadow under its upper edge and light on the lower one."""
    shape = outline.convert("RGBA").split()[3].filter(ImageFilter.MaxFilter(23)).filter(ImageFilter.GaussianBlur(3))
    shape = shape.point(lambda alpha: 255 if alpha > 127 else 0).filter(ImageFilter.GaussianBlur(1.2))
    plain = lambda color: Image.new("RGBA", shape.size, color)

    lit_edge = plain((0, 0, 0, 0))
    lit_edge.paste((164, 128, 224, 255), (0, 0), ImageChops.subtract(shifted(shape, 9), shape).filter(ImageFilter.GaussianBlur(1)))
    hollow = Image.composite(plain((66, 42, 118, 255)), plain((38, 22, 74, 255)), Image.linear_gradient("L").resize(shape.size))
    shadow = ImageChops.invert(shifted(shape, 34)).filter(ImageFilter.GaussianBlur(16))
    return Image.composite(Image.composite(plain((14, 7, 30, 255)), hollow, shadow), lit_edge, shape)


with tempfile.TemporaryDirectory() as folder:
    subprocess.run(["node", HERE / "pictures/render.js", folder], check=True)
    for name in ("podium.png", "icon_battle.png"):
        Image.open(Path(folder) / name).save(OUTPUT / name)
    dent(Image.open(Path(folder) / "pawn_outline.png")).save(OUTPUT / "pawn_dent.png")
