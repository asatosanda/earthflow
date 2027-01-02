import json

import numpy as np
import pytest
from PIL import Image

from tools.wind import build

needs_maps = pytest.mark.skipif(not (build.OUTPUT / "manifest.json").exists(), reason="run python -m tools.wind.build first")


def test_index_gives_the_right_bytes():
    index = "1:0:d=2026011000:UGRD:850 mb:anl:\n2:500:d=2026011000:VGRD:850 mb:anl:\n3:900:d=2026011000:UGRD:250 mb:anl:"
    assert build.find(index, "VGRD", "850 mb") == (500, 899)
    assert build.find(index, "UGRD", "250 mb") == (900, None)
    with pytest.raises(ValueError):
        build.find(index, "VGRD", "250 mb")


def test_encoding_keeps_calm_and_direction():
    east, north = np.array([[0.0, 50, -50]]), np.array([[0.0, -10, 25]])
    dots, strongest = build.encode(east, north)
    assert strongest == 50
    assert tuple(dots[0, 0]) == (128, 128, 0)
    assert dots[0, 1, 0] == 255 and dots[0, 2, 0] == 1
    back = build.decode(dots, strongest)
    assert np.abs(back[0] - east).max() <= 50 / 254 and np.abs(back[1] - north).max() <= 50 / 254


def test_blending_is_exact_for_an_even_slope():
    rows, columns = np.mgrid[0:build.HEIGHT, 0:build.WIDTH]
    values = (90 - rows / 2) * 3 + (columns / 2 - 180)
    assert build.blend(values, 12.3, -45.6) == pytest.approx(-45.6 * 3 + 12.3)
    assert build.blend(values, -180, -90) == pytest.approx(-450)


@needs_maps
def test_every_map_matches_noaa():
    manifest = json.loads((build.OUTPUT / "manifest.json").read_text())
    for level, listed in zip(build.CONFIG["levels"], manifest["levels"]):
        worst, square = 0, []
        for number, when in enumerate(build.times()):
            dots = np.asarray(Image.open(build.OUTPUT / level["folder"] / f"{number}.png"))
            strongest = listed["strongest"][number]
            for variable, ours in zip(("UGRD", "VGRD"), build.decode(dots, strongest)):
                off = np.abs(ours - build.read(build.grib_path(when, level, variable), when))
                assert off.max() <= strongest / 254 + 0.001
                worst = max(worst, off.max())
                square.append((off ** 2).mean())
        print(f"{level['name']}: strongest {max(listed['strongest']):.1f} m/s one way, worst difference {worst:.2f} m/s, typical {np.mean(square) ** 0.5:.2f} m/s")


@needs_maps
def test_wind_blows_the_way_the_atmosphere_does():
    """Westerly jets in the middle latitudes and easterly trade winds near the equator, averaged over ten days."""
    def average(folder, south, north):
        manifest = json.loads((build.OUTPUT / "manifest.json").read_text())
        level = next(l for l in manifest["levels"] if l["folder"] == folder)
        rows = slice(int((90 - north) * 2), int((90 - south) * 2))
        return np.mean([build.decode(np.asarray(Image.open(build.OUTPUT / folder / f"{i}.png")), s)[0][rows].mean()
                        for i, s in enumerate(level["strongest"])])
    assert average("jet", 25, 45) > 20
    assert average("jet", -55, -40) > 15
    assert average("low", 5, 15) < -3
