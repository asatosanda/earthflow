# Performance

The goal is 60 frames per second. These are the only measurements so far. Run
[the speed check](https://asatosanda.github.io/earthflow/?check=speed) to measure your own computer: it takes about
a minute and shows the same numbers.

## MacBook with an Apple M3, Chrome, 2912 × 1710 pixels

Measured 31 December 2026, with the version from before the sun and the air were added.

| | Frames per second | Middle frame time | Slowest 1% of frames |
| --- | --- | --- | --- |
| Empty screen | 120 | 8.0 ms | 9.0 ms |
| Globe | 120 | 8.0 ms | 9.0 ms |
| Globe and 102,400 particles | 118 | 8.0 ms | 12.0 ms |

This screen shows at most 120 frames per second, so the first rows say "at least 120".

## Not measured

- The sun and the air, on a computer with a graphics card.
- Any other computer, phone or browser.
- With Low Power Mode or Chrome's Energy Saver on, this Mac may show 30 frames per second whatever is drawn.
