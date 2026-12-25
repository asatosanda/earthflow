"""Turn NOAA's global wind maps into small pictures that the app can load:

    python -m tools.wind.build

Each picture covers the world, one dot per half degree, starting at 180 W, 90 N. Red is the wind towards the
east and green the wind towards the north. A value of 128 is calm, and 1 and 255 are the map's strongest wind
in either direction, which is listed in manifest.json.

NOAA packs hundreds of weather maps into one file. An index next to it says where each map starts, so only the
two maps needed are downloaded. They are kept in data/wind.
"""
import json
import time
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta
from pathlib import Path

import eccodes
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CONFIG = json.loads((Path(__file__).parent / "config.json").read_text())
DOWNLOADS = ROOT / "data" / "wind"
OUTPUT = ROOT / "unity/Assets/StreamingAssets/wind"
BUCKET = "https://noaa-gfs-bdp-pds.s3.amazonaws.com"
WIDTH, HEIGHT = 720, 361


def download(url, first=None, last=None):
    request = urllib.request.Request(url)
    if first is not None:
        request.add_header("Range", f"bytes={first}-{'' if last is None else last}")
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=60) as reply:
                return reply.read()
        except OSError:
            if attempt == 3:
                raise
            time.sleep(2 ** attempt)


def find(index, variable, field):
    """The first and last byte of one map, from NOAA's index. Last is None for the final map in the file."""
    lines = index.splitlines()
    for i, line in enumerate(lines):
        if f":{variable}:{field}:" in line:
            last = int(lines[i + 1].split(":")[1]) - 1 if i + 1 < len(lines) else None
            return int(line.split(":")[1]), last
    raise ValueError(f"{variable} at {field} is not in NOAA's index")


def fetch(when):
    """Download the wind maps of one moment. They are NOAA's starting state for a forecast, not the forecast."""
    url = f"{BUCKET}/gfs.{when:%Y%m%d}/{when:%H}/atmos/gfs.t{when:%H}z.pgrb2.0p50.f000"
    index = None
    for level in CONFIG["levels"]:
        for variable in ("UGRD", "VGRD"):
            path = grib_path(when, level, variable)
            if path.exists():
                continue
            index = index or download(url + ".idx").decode()
            path.parent.mkdir(parents=True, exist_ok=True)
            part = path.with_suffix(".part")
            part.write_bytes(download(url, *find(index, variable, level["field"])))
            part.rename(path)


def grib_path(when, level, variable):
    return DOWNLOADS / level["folder"] / f"{when:%Y%m%d%H}-{variable}.grib2"


def read(path, when):
    """Wind in m/s, with rows from 90 N to 90 S and columns from 180 W."""
    message = eccodes.codes_new_from_message(path.read_bytes())
    try:
        def get(key):
            return eccodes.codes_get(message, key)
        grid = (get("Ni"), get("Nj"), get("latitudeOfFirstGridPointInDegrees"), get("longitudeOfFirstGridPointInDegrees"))
        if grid != (WIDTH, HEIGHT, 90, 0):
            raise ValueError(f"{path} has an unexpected grid: {grid}")
        if f"{get('validityDate')}{get('validityTime'):04d}" != f"{when:%Y%m%d%H%M}":
            raise ValueError(f"{path} is for another time")
        values = eccodes.codes_get_values(message).reshape(HEIGHT, WIDTH)
    finally:
        eccodes.codes_release(message)
    return np.roll(values, WIDTH // 2, axis=1)


def encode(east, north):
    """The picture's dots, and the strongest wind they can hold."""
    strongest = float(max(np.abs(east).max(), np.abs(north).max()))
    dots = np.zeros((*east.shape, 3), np.uint8)
    for channel, values in enumerate((east, north)):
        dots[..., channel] = np.round(values / strongest * 127) + 128
    return dots, strongest


def decode(dots, strongest):
    return tuple((dots[..., channel].astype(float) - 128) / 127 * strongest for channel in (0, 1))


def times():
    start = datetime.strptime(CONFIG["start"], "%Y-%m-%dT%H:%M:%SZ")
    return [start + timedelta(hours=CONFIG["hours"] * i) for i in range(CONFIG["count"])]


def convert(level, number, when):
    dots, strongest = encode(*(read(grib_path(when, level, v), when) for v in ("UGRD", "VGRD")))
    path = OUTPUT / level["folder"] / f"{number}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(dots).save(path, compress_level=9)
    return round(strongest, 3), path.stat().st_size


def main():
    with ThreadPoolExecutor(8) as pool:
        list(pool.map(fetch, times()))
        manifest = {key: CONFIG[key] for key in ("start", "hours", "count")} | {"levels": []}
        total = 0
        for level in CONFIG["levels"]:
            results = list(pool.map(lambda item: convert(level, *item), enumerate(times())))
            total += sum(size for _, size in results)
            shown = {key: level[key] for key in ("folder", "name", "range", "speedUp")}
            manifest["levels"].append(shown | {"strongest": [strongest for strongest, _ in results]})
    (OUTPUT / "manifest.json").write_text(json.dumps(manifest))
    print(f"{CONFIG['count'] * len(CONFIG['levels'])} maps, {total / 1e6:.1f} MB in {OUTPUT}")


if __name__ == "__main__":
    main()
