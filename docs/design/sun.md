# The sun

## In plain words

Hold an orange near a lamp. One half is bright and the other half is dark. Turn the orange, and every spot moves
through light and dark. That is day and night.

So the app needs to know just one thing: **which spot on Earth has the Sun straight overhead right now?** The side
around that spot has day, and the other side has night.

The spot moves for two reasons. Earth turns once a day, so the spot runs west, all the way around. And Earth's
axis is tilted, so over a year the spot drifts north and south. In January it is south of the equator, which is
why the far north stays dark all day.

**Say it in an interview:** "I compute the sun's direction from the date with a short almanac formula, and I
checked it against NASA JPL's ephemeris. It is within about a hundredth of a degree."

## Method

1. Count the days since noon on 1 January 2000.
2. Find how far Earth is along its yearly path. The path is slightly stretched, so two small corrections are added.
3. Use the tilt of Earth's axis to turn this into a direction among the stars.
4. Subtract how far Earth has turned. This leaves the longitude and latitude with the Sun overhead.

On the globe, the brightness of the ground is the cosine of the angle between "up" and the Sun. Light that comes
in at a slant spreads over more ground, so each spot gets less. The Sun follows the same clock as the wind.

## Validation

`tests/core/sun-cases.csv` has the Sun's place from NASA JPL's DE440 ephemeris, read with NAIF's SPICE toolkit by
`tools/sun/cases.py`. It has 52 moments: every six hours of the wind's ten days, and about monthly through 2026.

**The largest difference is 0.010°**, about 1.1 km on the ground. The Sun itself looks 0.5° wide.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| Shipping NASA's ephemeris files | Tens of megabytes, for a difference nobody could see |
| A sun that just circles the equator | Up to 23° wrong, with no seasons |

## Assumptions and limits

- The Sun is treated as a point, infinitely far away. Real sunset is a little softer.
- The formula is made for the years 1950 to 2050.
- The night side is lit a little so that you can still read the map. That part is not real.
- There are no clouds and no city lights.

## Interview questions

**1. How do you find where the Sun is overhead?**
From the date I get the Sun's direction among the stars, then I subtract Earth's rotation angle.

**2. How do you know it is right?**
I compared 52 moments with JPL's DE440 ephemeris through SPICE. The largest difference was 0.010 degrees.

**3. Why not use SPICE in the app?**
It would add big files, and the error is already fifty times smaller than the width of the Sun in the sky.

**4. Why is the light a cosine?**
A slanted beam spreads over more ground. The same energy over more area is dimmer.

**5. Why is there a difference at all?**
The formula leaves out small effects, like the pull of the Moon and planets on Earth's path.

## Sources

- The Astronomical Almanac's low precision formulas for the Sun.
- NASA JPL's DE440 and NAIF's [generic kernels](https://naif.jpl.nasa.gov/pub/naif/generic_kernels/).
