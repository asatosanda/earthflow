# Earthflow

[![Tests](https://github.com/asatosanda/earthflow/actions/workflows/tests.yml/badge.svg)](https://github.com/asatosanda/earthflow/actions/workflows/tests.yml)

A globe in your browser that will show the world's winds. So far it has the globe itself, with NASA's pictures
of Earth that get sharper as you zoom in. Wind comes next.

| Control | |
| --- | --- |
| Drag, arrow keys or W A S D | Turn the globe |
| Scroll, + and - | Zoom |

## How it is built

`unity/Assets/Core` is plain C# with no Unity code, so it can be tested in seconds. It decides which pictures
to show and how the camera moves. `unity/Assets/View` draws the result and reads the mouse and keyboard. The
scene is created from code, and GitHub tests and builds every push with Unity 6000.3.31f1.

[How the globe works](docs/design/globe.md)

## Run the tests

You need Python 3.13 and the .NET 8 SDK.

```
pip install -r requirements.txt
python -m pytest
dotnet test tests/core
```

## Credits

Pictures are from NASA's Global Imagery Browse Services. NASA does not endorse this project. See
[CREDITS.md](CREDITS.md).
