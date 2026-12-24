"""Renders the pictures of the interface made from 3D models: the podium and the die.

Needs Node, once `npm install` in `pictures/`, and Pillow. Run after a change of the pawn base or the die.
"""
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
OUTPUT = HERE.parents[2] / "Client/Assets/Ui"


with tempfile.TemporaryDirectory() as folder:
    subprocess.run(["node", HERE / "pictures/render.js", folder], check=True)
    for name in ("podium.png", "icon_battle.png"):
        Image.open(Path(folder) / name).save(OUTPUT / name)
