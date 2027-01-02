# The glow of the air

## In plain words

Shine a flashlight through a glass of water with one drop of milk in it. You see the beam from the side, because
the milk bounces some light towards your eye. Air does the same with sunlight.

Air bounces blue light about six times as much as red light. So seen from space, Earth has **a thin blue line
around its edge**. Near sunset, light travels a long way through the air. Most of the blue is lost on the way, so
the glow turns orange.

For every dot on the screen, the app follows the line of sight through the air and stops at a few places. At each
place it asks: how much sunlight gets here, how much of it bounces towards the camera, and how much survives the
trip back? Then it adds up the answers.

![Sunlight comes down, bounces once in the air, and goes to the camera](../images/air.svg)

**Say it in an interview:** "It is a single scattering ray march with a precomputed transmittance table. I
checked the shader against a slow, nearly exact calculation of the same model."

## Method

**What is in the air.**

| | Effect | Where |
| --- | --- | --- |
| Air molecules | Bounce light in all directions, blue the most (Rayleigh scattering) | Thins out by 63% every 8 km |
| Haze | Bounces all colors, mostly forward, and absorbs some (Mie scattering) | Thins out by 63% every 1.2 km |
| Ozone | Absorbs green and red light, which keeps the sky blue at dusk | 10 to 40 km up, most at 25 km |

**How much light survives.** Light fades by the same share for every equal amount of air:

    light left = e^(−amount of air on the way)

**A table for that.** Adding up the air towards the Sun at every stop would be a loop inside a loop. The answer
depends on only two numbers, the height and the angle to "up", so C# works it out once for 128 angles and 64
heights. The shader just looks it up.

**Few stops, well placed.** Most of the air is near the ground. The stops are close together there and far apart
higher up, so 8 stops are enough. Lines that miss the ground get 8 on the near side and 8 on the far side.

**Earth's shadow.** A stop gets no sunlight if the ground is between it and the Sun.

## Validation

The slow version uses the same formulas with 600 stops, and 600 more towards the Sun from each one. On this scale,
a white field in full sunlight is 1, and the brightest air in the test is 0.39.

| Stops | Average difference | Largest difference |
| --- | --- | --- |
| 6 | 0.0012 | 0.015 |
| **8, used in the app** | **0.0006** | **0.007** |
| 16 | 0.0002 | 0.002 |

One step of a normal screen's brightness is 0.004. These numbers are from C#.

The page itself has a second check. [`?check=air`](https://asatosanda.github.io/earthflow/?check=air) draws 240 lines
of sight with the real shader and compares them with the slow version in C#. The average difference is
0.0004 and the largest is 0.004, both on a Mac with an Apple M3 and in Chrome without a graphics card.

This shows that the shader solves the model correctly. It does not show that the model matches a photo of Earth.
The scattering of the air molecules is set from published optical depths (Bodhaine et al., 1999).

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| A blue ring painted around the globe | Would not change with the Sun, and there would be nothing to check |
| Adding up the air towards the Sun at every stop | Many times the work, for the same picture |
| The full method with light that bounces many times | Needs several more tables. It matters most at dusk and near the ground, less from space |

## Assumptions and limits

- Light bounces only once. Real air is a little brighter, most of all in blue and at dusk.
- Light that bounces off the ground and then lights the air is left out.
- The same clear air everywhere, with no clouds or weather. The haze is an average from a published model.
- Three colors stand for the whole rainbow.
- The picture is brightened by a fixed amount, like a camera's exposure. That was chosen by eye.

## Interview questions

**1. Why is the edge blue, and orange at sunset?**
Air molecules scatter blue light about six times as much as red. On a long path the blue is scattered away, and
red and orange are left.

**2. What does the table save?**
A loop inside a loop. The light lost on the way to space depends on only height and angle, so I compute it once.

**3. How did you choose 8 stops?**
I compared 6 to 24 stops with a 600-stop version. With 8, the average difference is far below what a screen can show.

**4. What is missing from your model?**
Mainly multiple scattering. I would add it with a second table, as Hillaire did in 2020.

**5. How do you avoid rounding errors at the size of a planet?**
Graphics cards use about 7 digits. I measure along each line from the point closest to Earth's center, not from
the camera, so the numbers stay small where precision matters.

## Sources

- Hillaire (2020), [A Scalable and Production Ready Sky and Atmosphere Rendering Technique](https://diglib7.eg.org/bitstream/handle/10.1111/cgf14050/v39i4pp013-022.pdf),
  for the haze and ozone numbers.
- Bodhaine et al. (1999), [On Rayleigh Optical Depth Calculations](https://reef.atmos.colostate.edu/~odell/at721/resources/rayleighOpticalDepth.pdf),
  for the air molecules.
- Bruneton and Neyret (2008), "Precomputed Atmospheric Scattering", for how the table is laid out.
- Cornette and Shanks (1992), for the direction in which haze scatters light.
