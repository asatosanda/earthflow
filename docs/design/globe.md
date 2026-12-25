# The globe

## In plain words

Imagine covering a ball with square photos. From across the room, a few big photos are enough. When you walk
up to one spot, you swap the photo there for four smaller ones that show more detail. You never swap photos on
the back of the ball, because you can't see them.

![One picture is replaced by four sharper ones as you get closer](../images/tiles.svg)

Each photo is called a **tile**. NASA has already cut its picture of Earth into tiles, and the app asks for
only the ones you are looking at.

**Say it in an interview:** "It's a quadtree of map tiles. I pick the level where one dot of the picture covers
about one dot of the screen."

## Method

**NASA's grid.** The tiles come from NASA's Global Imagery Browse Services (GIBS). Each has 512 × 512 dots. At
level 0 a tile is 288° wide, and the width halves at every level:

    width of a tile = 288° / 2^level

Level 3, at 36°, is the first that fits the globe exactly: 10 tiles around and 5 from pole to pole. The app uses
levels 3 to 7. At level 7 one dot is about 490 m on the ground.

**When to split.** A dot on the ground looks smaller from farther away. Its size as an angle is about its width
divided by its distance. When that is larger than the angle of one screen dot, the picture would look blurry,
so the tile is replaced by its four children.

    split when   dot width / distance  >  2 tan(20°) / screen height

20° is half the camera's 40° view.

**What to skip.** Two checks remove tiles nobody can see:

- *Over the horizon.* From a distance D from the center of a globe of radius 1, you can see places up to an
  angle whose cosine is 1 / D. The tile is skipped if even its nearest point is past that.
- *Off the screen.* A ball around the tile is compared with the four sides of the view.

**No holes.** A tile stays underneath until all four children have arrived and faded in. Below everything is one
picture of the whole Earth that ships with the app. If NASA's service stops answering, that is what you see.

**Bending the picture.** Each tile starts as a flat 32 × 32 grid. The shader, a small program on the graphics
card, moves every corner onto the globe:

    x = cos(lat) sin(lon)     y = sin(lat)     z = -cos(lat) cos(lon)

**Moving.** The ground below the middle of the screen follows your pointer. When you let go, the speed fades by
the same share every moment:

    speed(t) = speed(0) e^(-t / 0.4 s)

The code uses the exact distance this gives over a frame, not speed × time. So the globe glides equally far at
30 or 120 frames per second.

## Rejected alternatives

| Idea | Why not |
| --- | --- |
| One big picture | At level 7 the whole Earth is 81,920 × 40,960 dots, or about 10 GB in memory |
| Web Mercator tiles, as in street maps | They stop at 85° and stretch near the poles. Jet streams circle the poles |
| Hiding cracks with strips at tile edges | Not needed. The picture underneath shows through any gap, and gaps are far smaller than one screen dot |

## Assumptions and limits

- Earth is a perfect ball. The real one is about 0.3% flatter at the poles, too little to see here.
- Near the poles, tiles become slivers and hundreds would be needed. The split rule uses an in-between dot size
  there, so the poles look a little softer.
- Screens taller than 1200 dots get the detail of 1200. This limits memory.
- Blue Marble is a cloud-free picture put together from many days. It is not live.

## Validation

| Check | Result |
| --- | --- |
| Tile sizes against NASA's published grid, levels 3 to 7 | Same |
| Every visible place is drawn once, from 96 viewpoints | Yes |
| Most tiles needed by one view, up to 1200 dots tall | 174, and the app keeps 200 |
| Gliding at 10 and 120 frames per second | Same distance |

## Interview questions

**1. Why tiles and not one image?**
The full picture would need about 10 GB. Tiles load only what is visible, at the sharpness that is useful.

**2. How do you choose the level?**
I compare the angle of one picture dot with the angle of one screen dot. If the picture dot is bigger, I split.

**3. What happens when the network is slow or down?**
Coarser tiles stay until finer ones are ready, and a built-in picture is under them all. Failed downloads are
tried again after 1, 2, 4 seconds and so on, up to 30. After four failures in a row, the app sends one request
at a time until one works.

**4. Why doesn't the globe need a depth buffer?**
A ball never hides part of its own front. If the back is skipped, drawing coarse tiles first and fine ones last
is enough.

**5. What went wrong while you built it?**
The app first planned to keep 160 tiles, but a test showed that one view can need 174. It would have thrown away
tiles that were in use and downloaded them again forever. Now it keeps 200 and never drops one that is in use.

## Sources

- [NASA GIBS documentation](https://nasa-gibs.github.io/gibs-api-docs/access-basics)
- [GIBS list of layers and grids](https://gibs.earthdata.nasa.gov/wmts/epsg4326/best/1.0.0/WMTSCapabilities.xml)
