"""Where the game reads the generated files from. Matches AssetFolders in Shared/Contracts/Assets/AssetNames.cs."""
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[3] / "Client" / "Assets"
MODELS, EFFECTS, ICONS, SOUNDS = (ASSETS / name for name in ("Models", "Effects", "Icons", "Sounds"))
TEXTURES = EFFECTS / "Textures"

# Godot fills in the rest on the first import. Mipmaps keep the pictures smooth when they are drawn small.
TEXTURE_IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=0
mipmaps/generate=true
detect_3d/compress_to=0
"""


def save_texture(image, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)
    settings = path.with_name(path.name + ".import")
    if not settings.exists():
        settings.write_text(TEXTURE_IMPORT)
