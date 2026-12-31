# Credits

## Pictures of Earth

Blue Marble with shaded relief and ocean depth, from NASA. The app downloads it as you look around, and
`unity/Assets/View/Resources/Earth.jpg.bytes` is a small copy for when that is not possible.

We acknowledge the use of imagery provided by services from NASA's
[Global Imagery Browse Services (GIBS)](https://www.earthdata.nasa.gov/gibs), part of NASA's Earth Science Data
and Information System (ESDIS).

## Wind

Global Forecast System, 0.5 degree, 10 to 20 January 2026, from the National Oceanic and Atmospheric
Administration (NOAA), through the
[NOAA Open Data Dissemination program](https://registry.opendata.aws/noaa-gfs-bdp-pds). NOAA lets anyone use
the data. The maps in this project are changed: they are stored with less precision. They are not original NOAA
data.

## The Sun and the air

The Sun's place is tested against NASA JPL's DE440 ephemeris, read with the SPICE toolkit from NASA's Navigation and
Ancillary Information Facility (NAIF). The haze and ozone numbers are from Hillaire (2020), and the scattering of air
molecules is from Bodhaine et al. (1999). Links are in the design notes for [the sun](docs/design/sun.md) and
[the air](docs/design/air.md).

## Random numbers in the particle shader

"pcg3d" from Jarzynski and Olano (2020), "Hash Functions for GPU Rendering", Journal of Computer Graphics
Techniques 9(3).

NASA and NOAA do not endorse this project.
