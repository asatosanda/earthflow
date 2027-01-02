# The controls

## In plain words

Think of a video player. There is a play button, a bar you can drag to another moment, and a few switches. This is
the same, but the video is ten days of wind around the whole Earth.

There is one extra tool: **the probe**. Click the globe, and it works like a weather station you can drop anywhere.
It tells you how fast the wind blows there and where it comes from.

To find where you clicked, imagine a straight stick from your eye, through the pointer, to the globe. The probe goes
where the stick first touches it.

![A click becomes a line from the camera, which meets the globe at one place](../images/probe.svg)

**Say it in an interview:** "A click becomes a ray. I intersect it with the sphere, read the two nearest wind maps
there, and blend them in time. It is within half a meter per second of NOAA's own numbers."

## Method

**From click to place.** Walk along the line to the point closest to Earth's center. If that point is farther away
than 1, the globe's radius, the line misses. Otherwise, by Pythagoras, step back by:

    step back = √(1 − distance²)

**From place to wind.** The place is between four dots of the wind map, and the time is between two maps. The probe
blends the four dots, the nearer the more, and then the two maps the same way. The particles do exactly the same on
the graphics card.

**Direction.** Weather reports name the wind by where it comes *from*. A west wind blows towards the east.

**Dragging the time.** The bar can pass 40 maps in a second, and each is a download. So the Sun and the date follow
the bar right away, but the app asks for wind maps only when the bar rests for 0.15 seconds.

**Keyboard.** Everything works without a mouse. The arrow keys have two jobs, so there is one rule: they turn the
globe, unless you selected a button or the slider with Tab. The selected one has a yellow frame, and Esc lets go.

**Screen size.** Text has the same size as on a normal web page, also on sharp screens. The buttons move to a new line
when the window is narrow.

## Validation

[`?check=probe`](https://asatosanda.github.io/earthflow/?check=probe) reads 600 random places, at 12 random times and
all three heights. It compares them with NOAA's numbers from before they were rounded for the app.

| | Result in Chrome |
| --- | --- |
| Average difference | 0.09 m/s |
| Largest difference | 0.40 m/s |
| Fastest wind in the test | 75 m/s |
| Largest miss of 81 clicks, seen from 15,290 km up | 0.5 km |

One dot on a screen 450 dots high covers about 25 km on the ground from there, so your hand is the larger error.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| Buttons made with HTML on top of the page | Better for screen readers, but they would not work in a desktop or VR version |
| Reading the wind back from the graphics card | The app would have to wait for it. Two maps in C# give the answer right away |
| Loading all 123 maps at the start | 30 MB before you see anything |

## Assumptions and limits

- **Screen readers cannot read the buttons.** Unity draws them as a picture. A list of them in HTML would fix this.
- The probe reads the model NOAA uses to start its forecast, every 50 km or so. It is not a real weather station, and
  it misses gusts and small valleys.
- Between two maps, 6 hours apart, the wind is assumed to change evenly.
- On a phone the buttons cover much of the globe. It is made for laptops.

## Interview questions

**1. How do you turn a click into a place on Earth?**
I make a ray from the camera through the pointer and find where it first meets the sphere.

**2. How do you know the probe is right?**
I compared 600 random readings with NOAA's original data. The largest difference was 0.40 m/s, from storing each
number in one byte.

**3. What happens if someone drags the slider quickly?**
Downloads wait until it rests for 0.15 seconds. Until the new maps arrive, the old wind keeps blowing.

**4. How did you make it work without a mouse?**
Tab selects, a clear frame shows what is selected, and every action has a key. One rule decides who gets the arrow keys.

**5. What would you improve?**
Screen reader support. Unity's web player draws to a canvas, so I would mirror the controls in HTML.
