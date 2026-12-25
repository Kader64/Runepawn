"""Renders the podium of the main screen.

Needs Node, once `npm install` in `pictures/`, and Pillow.
"""
import subprocess
import tempfile
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
OUTPUT = HERE.parents[2] / "Client/Assets/Ui"


with tempfile.TemporaryDirectory() as folder:
    subprocess.run(["node", HERE / "pictures/render.js", folder], check=True)
    Image.open(Path(folder) / "podium.png").save(OUTPUT / "podium.png")
