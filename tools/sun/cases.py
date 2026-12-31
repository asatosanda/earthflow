"""Write tests/core/sun-cases.csv, the Sun's place according to NASA JPL, for the tests:

    pip install spiceypy
    python -m tools.sun.cases <folder with the files below>

From https://naif.jpl.nasa.gov/pub/naif/generic_kernels: lsk/naif0012.tls, pck/pck00011.tpc,
spk/planets/de440s.bsp and pck/earth_latest_high_prec.bpc.
"""
import sys
from datetime import datetime, timedelta
from pathlib import Path

import spiceypy as spice

FILES = ("naif0012.tls", "pck00011.tpc", "de440s.bsp", "earth_latest_high_prec.bpc")
OUTPUT = Path(__file__).resolve().parents[2] / "tests/core/sun-cases.csv"


def main(folder):
    for name in FILES:
        spice.furnsh(str(Path(folder) / name))
    lines = ["utc,longitude,latitude"]
    # The wind's ten days every six hours, and then about once a month for a year at changing hours.
    start = datetime(2026, 1, 10)
    moments = [start + timedelta(hours=6 * i) for i in range(41)] + [start + timedelta(days=30, hours=7) * i for i in range(1, 12)]
    for when in moments:
        # Where the Sun is seen from the Earth's center, on the turning Earth.
        place, _ = spice.spkpos("SUN", spice.str2et(when.isoformat()), "ITRF93", "LT+S", "EARTH")
        _, longitude, latitude = spice.reclat(place)
        lines.append(f"{when:%Y-%m-%dT%H:%M:%SZ},{longitude * spice.dpr():.5f},{latitude * spice.dpr():.5f}")
    OUTPUT.write_text("\n".join(lines) + "\n")
    print(f"{len(moments)} moments in {OUTPUT}")


if __name__ == "__main__":
    main(sys.argv[1])
