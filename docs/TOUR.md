# How to write the tour

All the words are in [`unity/Assets/View/Resources/Tour.json`](../unity/Assets/View/Resources/Tour.json). You can
change them on GitHub: open the file, click the pencil, edit, and click "Commit changes". The page is built again in
about 5 minutes.

Each stop looks like this:

```json
{
  "title": "Ten kilometers up",
  "text": "Same place, same moment, but about as high as airliners fly. Now it is {speed}.",
  "time": "2026-01-11T03:00:00Z",
  "height": "jet",
  "view": { "longitude": 139.7, "latitude": 35.7, "altitude": 1.0 },
  "marker": { "longitude": 139.7, "latitude": 35.7 }
}
```

To write your own words, change only `title` and `text`, between the quotes. Keep the commas and quotes as they are.

- **Real numbers.** The app replaces `{speed}` with the wind at the marker, such as "74 m/s (166 mph)", and `{from}`
  with where it comes from, such as "west". So the numbers are always right.
- **Length.** One to three short sentences, at most 320 letters.
- **When you are done,** change `"placeholder": true` at the top to `false`. Then the line "Placeholder text"
  disappears.

If you want to move a stop:

| | |
| --- | --- |
| `time` | UTC, from 2026-01-10T00:00:00Z to 2026-01-20T00:00:00Z |
| `height` | `ground` (10 m), `low` (1.5 km) or `jet` (10 km) |
| `view` | Where the camera looks. West and south are negative. `altitude` is in globe radii, from 0.12 to 3.5 |
| `marker` | Where the wind is read. It must be visible from the camera |

GitHub checks the file after every change. If the Tests mark on the commit turns red, click it to see which stop
has a mistake.

## What the stops show

| Stop | What to look at |
| --- | --- |
| 1. Down here | The gentle wind at the ground in Tokyo |
| 2. Ten kilometers up | The same place and moment, about ten times as fast |
| 3. A river of air | The fast middle of the jet stream, south of Japan |
| 4. Across the Pacific | It goes on for thousands of kilometers |
| 5. It bends | The waves over North America |
| 6. Free speed for planes | The wind that helps flights from America to Europe |
| 7. The south has one too | The southern jet stream |
| 8. Why it is there | Fast between warm and cold air, slow near the equator |

Facts you can use, with sources:

- Jet streams are typically about 30,000 feet (9 km) up and can be faster than 275 mph. They follow the boundaries
  between hot and cold air, Earth's rotation is also responsible for them, and both halves of Earth have them.
  ([NOAA JetStream](https://www.noaa.gov/jetstream/global/jet-stream))
- They blow from west to east, average about 110 mph, and make eastbound flights faster.
  ([NOAA NESDIS](https://www.nesdis.noaa.gov/about/k-12-education/atmosphere/what-the-jet-stream))
