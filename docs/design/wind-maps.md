# The wind maps

## In plain words

Picture graph paper wrapped around the world, with a small arrow at every crossing that shows which way the wind
blows and how hard. That is a wind map. NOAA, the US weather agency, makes a new one every six hours.

Each arrow is stored as two numbers: how fast the air moves east, and how fast it moves north. A picture also
stores numbers at every dot, for red and green. So the app keeps **east as red and north as green**, and each
wind map becomes a small picture that a browser can load.

**Say it in an interview:** "I store wind as the red and green of an image, because graphics cards are built to
read and blend images."

## Method

**Source.** NOAA's Global Forecast System, every six hours from 10 to 20 January 2026. Each file is NOAA's best
estimate of the air at that moment, which is the starting point of its forecast. It mixes measurements with a
weather model, so it is not a direct measurement everywhere.

**Heights.** 10 m above the ground, the 850 hPa pressure level (about 1.5 km up) and the 250 hPa level (about
10 km up, where jet streams are). A pressure level is not exactly flat, so the kilometers are approximate.

**Downloading little.** A NOAA file holds hundreds of maps. An index says where each one starts, so the script
downloads only the bytes of the maps it needs.

**Packing.** Every map has 720 × 361 arrows, one per half degree. That is 55 km apart at the equator. Each speed
becomes a whole number from 1 to 255:

    stored = round(127 × speed / strongest) + 128

*Strongest* is the largest east or north speed in that map, and 128 means calm. The largest rounding error is
half a step, or strongest / 254.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| Loading NOAA's files in the browser | They are large, in a format browsers can't read, and NOAA's storage does not allow other web pages to read them |
| NASA's MERRA-2 wind | It needs a login, so not everyone could rebuild the project |
| Two bytes per number | Twice the size, for errors that are already far below what you can see |

## Assumptions and limits

- Weather smaller than about 100 km, such as single thunderstorms, is not in the maps.
- Between two maps the wind changes evenly. A fast change within six hours is smoothed out.
- Up and down motion is left out.

## Validation

Every one of the 123 maps is compared with NOAA's numbers by the automated tests.

| Height | Largest difference | Typical difference |
| --- | --- | --- |
| 10 m | 0.20 m/s | 0.08 m/s |
| About 1.5 km | 0.26 m/s | 0.11 m/s |
| About 10 km | 0.42 m/s | 0.22 m/s |

Another test looks for known weather: strong winds from the west in both jet stream belts, and trade winds from
the east near the equator. It would fail if a map were upside down or shifted.

## Interview questions

**1. Why store wind in an image?**
The graphics card can read it directly, and blends between neighboring dots for free.

**2. What do you lose by using one byte?**
At most 0.42 m/s, in maps where the wind reaches over 100 m/s.

**3. Why east and north instead of direction and speed?**
Halfway between directions 359° and 1° should be 0°, but the average is 180°. East and north blend correctly.

**4. How do you know the map isn't flipped?**
The tests check that jet streams blow from the west and trade winds from the east, in the right places.

**5. Is this what the wind really was?**
It is NOAA's best estimate. It is best where there are many measurements, and less certain over empty oceans.

## Sources

- [NOAA Global Forecast System on AWS](https://registry.opendata.aws/noaa-gfs-bdp-pds)
