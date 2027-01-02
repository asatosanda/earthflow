# Performance

The goal is 60 frames per second. These are the only measurements so far. Run
[the speed check](https://asatosanda.github.io/earthflow/?check=speed) to measure your own computer: it takes about
a minute and shows the same numbers.

## MacBook with an Apple M3, Chrome, 2912 × 1710 pixels

Measured 2 January 2027, with the version from before the buttons and the time slider were added.

| | Frames per second | Middle frame time | Slowest 1% of frames |
| --- | --- | --- | --- |
| Empty screen | 120 | 8.0 ms | 10.0 ms |
| Globe | 120 | 8.0 ms | 10.0 ms |
| Globe, sun and air | 112 | 8.0 ms | 11.0 ms |
| Globe, sun, air and 102,400 particles | 117 | 9.0 ms | 13.0 ms |

This screen shows at most 120 frames per second, so the first rows say "at least 120". Each row is one run of 8
seconds. More is drawn in the last row than in the one above it, so 112 and 117 differ by chance, not because
particles make it faster.

## Not measured

- The buttons and the time slider, on a computer with a graphics card.
- Any other computer, phone or browser.
- With Low Power Mode or Chrome's Energy Saver on, this Mac may show 30 frames per second whatever is drawn.
