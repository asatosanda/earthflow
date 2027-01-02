# Earthflow

[![Tests](https://github.com/asatosanda/earthflow/actions/workflows/tests.yml/badge.svg)](https://github.com/asatosanda/earthflow/actions/workflows/tests.yml)

Watch the world's winds on a globe in your browser. 102,400 particles drift with real wind from ten days in
January 2026, on top of NASA's pictures of Earth. Day, night and the blue
glow of the air follow the real place of the Sun. You can see the jet streams about 10 km up, or the wind near
the ground.

**[Open it in your browser](https://asatosanda.github.io/earthflow/)** or
**[start with the jet stream tour](https://asatosanda.github.io/earthflow/?tour)**

| Control | |
| --- | --- |
| Drag, arrow keys or W A S D | Turn the globe |
| Scroll, + and - | Zoom |
| Click, or P for the middle of the screen | Read the wind there |
| Time slider, comma and period | Change the date and time |
| 1, 2, 3 | Wind 10 m above the ground, about 1.5 km up, or about 10 km up |
| Space | Pause |
| L | Sunlight on or off |
| T, then N and B | Start the tour, next stop, and back |
| G | Glow of the air on or off |
| H | Hide or show the wind |
| Tab, then arrow keys, Space and Esc | Select a button or the slider, use it, and let go |

## How it is built

`unity/Assets/Core` is plain C# with no Unity code, so it can be tested in seconds. It decides which pictures
to show and how the camera moves. `unity/Assets/View` draws the result and reads the mouse and keyboard. The
scene is created from code, and GitHub tests and builds every push with Unity 6000.3.31f1. A Python script in
`tools/wind` turns NOAA's weather files into small maps before each build.

Design notes, in plain words: [the globe](docs/design/globe.md), [the wind maps](docs/design/wind-maps.md),
[the particles](docs/design/particles.md), [the sun](docs/design/sun.md), [the air](docs/design/air.md),
[the controls](docs/design/controls.md) and [the tour](docs/design/tour.md). [How to write the tour](docs/TOUR.md)
explains how to change its words.

## Check it on your computer

- [Speed](https://asatosanda.github.io/earthflow/?check=speed): frame times with an empty screen, the globe, the
  sun and air, and the wind. Measured results are in [PERFORMANCE.md](PERFORMANCE.md).
- [Wind accuracy](https://asatosanda.github.io/earthflow/?check=wind): sends every particle around the globe in a
  made-up wind. They should come back to where they started.
- [Air accuracy](https://asatosanda.github.io/earthflow/?check=air): compares the glow from your graphics card with a
  slow, more exact calculation.
- [Probe accuracy](https://asatosanda.github.io/earthflow/?check=probe): compares the wind you read on the globe with
  NOAA's own numbers.

## Run the tests

You need Python 3.13 and the .NET 8 SDK.

```
pip install -r requirements.txt
python -m tools.wind.build
python -m pytest
dotnet test tests/core
```

## Credits

Pictures are from NASA's Global Imagery Browse Services, and wind is from NOAA's Global Forecast System. NASA and
NOAA do not endorse this project. See [CREDITS.md](CREDITS.md).
