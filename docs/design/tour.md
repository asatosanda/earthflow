# The tour

## In plain words

Think of a museum guide who walks you from painting to painting. The tour does that with the jet stream. It flies to
eight places, sets the date and height of the wind, and says a few words at each. You decide when to go on.

The hard part is the walk between two places. If the camera stays low, the ground races by and you feel dizzy. A bird
does it better: **it climbs, flies high above everything, and comes down at the end.** From high up, the same trip
looks slow and calm.

![The camera climbs, travels high up, and comes down again](../images/flight.svg)

**Say it in an interview:** "The camera follows van Wijk and Nuij's optimal zoom and pan path, moved onto a sphere.
The picture seems to move at the same speed all the way, and the flight respects the reduced motion setting."

## Method

**What the eye notices.** When the screen shows little ground, a small move looks big. So a sideways move is divided
by the width of the view, w. A zoom is also compared with w. With ρ for how much climbing is preferred:

    what the eye sees² = (ρ × sideways / w)² + (zoom / (ρ × w))²

Van Wijk and Nuij found the path for which this adds up to the least. On it, height follows a smooth hill (the
function 1 / cosh). People in their test liked ρ = 1.42 best, and the app uses √2.

**On a globe.** Their path is for a flat map. Here "sideways" is measured along the shortest line between the two
places on the globe, a great circle. The flight starts and stops gently, and takes 1.2 to 6 seconds.

**The wind at a stop.** The date stands still while you read, so the numbers stay true, but the particles keep
blowing. The speed in the text is not typed in. It is read from the map at the marker, like the probe does.

**You are in charge.** Drag, scroll or press an arrow key and the camera is yours again. If your computer is set to
reduce motion, the camera goes to each stop at once, without flying.

## Validation

- Every flight starts and ends exactly at its two views.
- The speed that the eye sees is constant along the path, before the gentle start and stop, to 3 decimals.
- It is a shorter path, as the eye sees it, than staying at the same height.
- A test reads the tour's text file and checks every date, height and marker, so a typing mistake shows up on GitHub.
- The whole tour was played in Chrome, from the first stop to the last.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| Moving in a straight line at one height | Crosses several screens of ground in a few seconds |
| Going on to the next stop by itself | People read at different speeds |
| Typing the wind speeds into the text | They could be wrong, or become wrong when a stop moves |

## Assumptions and limits

- The path is the best one on a flat map. On a globe it is only close to the best, most of all for long trips.
- The width of the view is measured on flat ground, which is less exact from high up.
- Real jet streams are never this still. The date stops so that you can look around.
- There is no voice, only text, and screen readers can't read it.

## Interview questions

**1. Why does the camera climb on the way?**
From higher up, the same trip crosses fewer screens of ground, so the picture moves less and is easier to follow.

**2. What does "optimal" mean here?**
It is the path with the least visible motion, if zooming and moving sideways are weighed with ρ = √2.

**3. How do you go from a flat map to a globe?**
I use the angle along a great circle as the distance, and turn the camera's direction along that circle.

**4. How do you know the numbers in the text are right?**
Nobody typed them. They come from NOAA's map at the marker, with the same code that I checked at 600 places.

**5. How did you think about accessibility?**
The reader sets the pace, every button has a key, and the flight is skipped for people who reduce motion.

## Sources

- Van Wijk and Nuij (2003), "Smooth and efficient zooming and panning", IEEE Symposium on Information Visualization.
- McCaleb and North (2018), [Smooth, Efficient, and Interruptible Zooming and Panning](https://arxiv.org/pdf/1801.09358),
  for the preferred ρ.
- Facts about the jet stream are listed in [how to write the tour](../TOUR.md).
