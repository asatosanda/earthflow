# Performance

The goal is 60 frames per second. These are the only measurements so far. Run
[the speed check](https://asatosanda.github.io/earthflow/?check=speed) to measure your own computer: it takes about
a minute and shows the same numbers.

## MacBook with an Apple M3, Chrome, 2912 × 1710 pixels

Both were measured on 2 January 2027.

| | Before the buttons | With the buttons in the app |
| --- | --- | --- |
| Empty screen | 120 fps | 120 fps |
| Globe | 120 fps | 120 fps |
| Globe, sun and air | 112 fps | 118 fps |
| Globe, sun, air and 102,400 particles | 117 fps, slowest 1% of frames 13.0 ms | 99 fps, slowest 1% 15.0 ms |

At 60 frames per second, each frame has 16.7 ms. So even the slowest 1% of frames are fast enough.

**These two runs cannot be compared fairly.** The second was zoomed in closer, which changes how much is drawn, and
each row is one run of 8 seconds. Later versions of the check always use the same view and date. This screen shows at
most 120 frames per second, so 120 means "at least 120".

## Not measured

- The buttons themselves. The check hid them until after these runs, and now it has a row for them.
- Any other computer, phone or browser.
- With Low Power Mode or Chrome's Energy Saver on, this Mac may show 30 frames per second whatever is drawn.
