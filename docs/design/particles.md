# The particles

## In plain words

You can't see a river's current, but if you drop leaves in it, you can watch them drift. Here the leaves are
102,400 particles, and the river is the wind.

Moving that many one by one would be slow. A graphics card is good at one thing: working out all the dots of a
picture at the same time. So the app hides the particles in a picture. **Each dot is one particle, and its color
is really its place on the globe.** Every frame, the graphics card paints a new picture in which every dot has
moved a little.

![The color of one dot says where one particle is, and the wind moves it](../images/particles.svg)

**Say it in an interview:** "WebGL 2 has no compute shaders, so I keep particle positions in a texture and update
them by drawing from one texture into another, back and forth."

## Method

**Two pictures.** A shader can't safely read a picture while painting it. So there are two: read from A and paint
B, then read from B and paint A. This is called ping-pong.

**Moving with the wind.** The simplest way, Euler's method, looks at the wind where the particle is and takes a
full step. On a curve it always drifts to the outside. The **midpoint method** takes half a step to look ahead,
then takes the full step with the wind it found there:

    halfway = p + wind(p) × dt / 2
    new p   = p + wind(halfway) × dt

After each step the particle is pulled back onto the globe's surface. Places are 3D points, not longitude and
latitude, so nothing special happens at the poles.

**Time.** Real wind is far too slow to watch: the jet stream needs about five days to circle Earth. The app speeds
up time, by 1.6 hours per second from the starting height, and by less when you zoom in. The two lower heights
run twice as fast. The date runs at the same pace, so particles follow the wind as it really changed.

**Trails.** The picture also keeps the last six places of each particle, saved every 0.2 seconds. The trail is a
thin ribbon through them. It lies on the globe, so it stays in place when you turn the view.

**Where particles live.** Only the part of the globe that can be on screen has particles. Each lives 2.5 to 6
seconds, fades out, and starts again at a random place there. This keeps the wind evenly covered at any zoom.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| Moving particles with C# | One processor core would have to do all the work. The graphics card does them side by side |
| Trails by slowly fading the old screen | Simple, but they smear when the globe turns |
| The classic Runge-Kutta method (RK4) | Four looks at the wind instead of two. The midpoint error is already far smaller than the errors in the map |

## Validation

**A wind with a known answer.** The test wind turns the whole globe like a solid ball around a tilted axis, at
100 m/s. After one turn, 40,000 km, each particle must be back where it started.

| Largest miss after 40,000 km | Euler | Midpoint | RK4 |
| --- | --- | --- | --- |
| 60 fps | 15 km | 0.007 km | below 0.0001 km |
| 10 fps | 90 km | 0.24 km | below 0.0001 km |

That uses the exact wind. The full test stores the same wind in a map with one byte per number, and moves all
102,400 particles with the real shader, in steps as large as at 10 fps. They miss by 4.5 km on average and 75 km
at most. Nearly all of that comes from rounding in the map, not from the method. The shader agrees with a
separate version in plain C# within 0.1 km. That was in Chrome without a graphics card. On a Mac with an
Apple M3 the average miss is 4.4 km, the largest 75 km, and the difference from C# at most 1 km. You can run it on
yours by adding `?check=wind` to the address.

## Assumptions and limits

- Particles stay at one height. Real air also rises and sinks.
- Particles are not real objects, and their number says nothing about how much air there is. Color shows speed.
- The 75 km case is the worst of 102,400 after a trip of nearly five days. On screen a particle lives for at most
  6 seconds, or about 10 to 20 hours of wind.

## Interview questions

**1. How do you move 100,000 particles in a browser at full speed?**
Their positions are pixels in a floating-point texture. One draw call updates them all on the graphics card.

**2. Why two textures?**
Reading and writing the same texture in one draw gives undefined results. I swap two instead.

**3. Why the midpoint method?**
I tested three. Euler was 15 km off after one trip around the globe, and midpoint was 7 meters off for only one
more look at the wind. RK4 was better still, but the wind map's own rounding is the larger error by far.

**4. How do you know the shader is right?**
I run it on a wind whose exact answer I know, read the positions back, and compare them with that answer and with
a second version in C#.

**5. Why 3D positions instead of longitude and latitude?**
Near a pole a small step can change longitude by 180°. In 3D it is just a small step.

## Sources

- Jarzynski and Olano (2020), "Hash Functions for GPU Rendering", Journal of Computer Graphics Techniques 9(3),
  for the random numbers in the shader.
