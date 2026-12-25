"""Make the small picture of the whole Earth that ships with the app:

    python -m tools.imagery.backup

The result is kept in the repository, so a build does not depend on NASA's picture service.
"""
import io
import urllib.request
from pathlib import Path

from PIL import Image

LAYER = "https://gibs.earthdata.nasa.gov/wmts/epsg4326/best/BlueMarble_ShadedRelief_Bathymetry/default/500m"
OUTPUT = Path(__file__).resolve().parents[2] / "unity/Assets/View/Resources/Earth.jpg.bytes"
# At level 2 a tile covers 72 degrees, so the third row is half empty.
LEVEL, ROWS, COLUMNS, TILE = 2, 3, 5, 512
SIZE = (2048, 1024)


def fetch(row, column):
    with urllib.request.urlopen(f"{LAYER}/{LEVEL}/{row}/{column}.jpeg", timeout=60) as reply:
        return Image.open(io.BytesIO(reply.read())).convert("RGB")


def join(fetch):
    """Put the tiles together and cut off the part below the south pole."""
    whole = Image.new("RGB", (COLUMNS * TILE, COLUMNS * TILE // 2))
    for row in range(ROWS):
        for column in range(COLUMNS):
            whole.paste(fetch(row, column), (column * TILE, row * TILE))
    return whole.resize(SIZE, Image.Resampling.LANCZOS)


if __name__ == "__main__":
    join(fetch).save(OUTPUT, "JPEG", quality=88)
    print(f"{OUTPUT}: {OUTPUT.stat().st_size / 1024:.0f} KB")
